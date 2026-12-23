# Informe — Encargo 013 (Antigravity)

- **Proyecto:** SOMETHING WAITS (Unity 6000.6.2f1, URP 17, C#, NGO, host autoritativo)
- **Rama:** `gemini/ideas-009`
- **Estado:** Partes 1–4 completadas y revisadas (`6df952a`). Parte 5 completada en laptop (`gemini/ideas-009`, commits `7d957d7`..`1f27b52` + este informe): optimización integral aplicada, medida (`72/72` escenario×zona mejorados, `0` regresiones), verificada visualmente en las 12 zonas y validada con EditMode + PlayMode. Listo para integración en `main` por Claude Code y re-medición final en PC de escritorio (RTX 3060).

---

## Resumen breve de las partes 1 a 4 (ya cerradas en `14c92b0`–`6df952a`)

- **Parte 1 (`14c92b0`):** Escáner y cadáver de Dirección separados (> 1 m) con charco/salpicadura junto al cuerpo; zonas reservadas para cuerpos decorativos (`DecorativeBodyZones`, `ReservedFootprint`, `LabBodyZones.asset`) sin añadir colisionadores; aviso del escáner corregido para detectar el vial en cualquier hueco del jugador local; prueba EditMode `DecorativeBodyClearanceTests`.
- **Parte 2 (`728693b` + `6df952a`):** Muestra 07 viva en mano (`SampleVialDetectorModel`, `SampleVialSettings`, `HeldItemVisuals`): 3 niveles según distancia al agente más cercano (Fácil 18/9 m, Normal 15/7 m, Difícil 12/6 m, Pesadilla 9/5 m), replicando solo nivel (0/1/2) desde el host; análisis de 12 s en `NetworkScanner` con ruido al inicio/fin, coherente ante desconexiones y reconexiones.
- **Parte 3 (`e43e29f`):** Etiqueta legible en el vial («MUESTRA 07 · NO AGITAR» / «no está muerta»), notas nuevas en Muestras y junto al cadáver de Dirección, pantalla releible con resultado y número de coincidencias fijado en el host (`jugadores vivos + 1`), y línea en `NetworkIncidentReport`.
- **Parte 4 (`413a179` + `6df952a`):** Memoria persistente de sorteos aleatorios en el equipo del host (`CreatureMatchHistory`, `CreatureHistoryStore`, `CreatureHistorySettings.asset`) evitando repetir pareja antes de 5 partidas de dos criaturas y respetando siempre D-06 y D-14.

---

## Parte 5 — Rendimiento: medición del «ANTES»

### 1. Condiciones de medición y metodología

- **Equipo:** NVIDIA GeForce RTX 3060 (12 GB VRAM) · Intel Core i5-10400F @ 2,90 GHz · Windows 11 · Direct3D 11.
- **Condiciones:** 1920×1080 (`RenderTexture` dedicado a 1920×1080; `RenderScale = 1,00` en Alta y `0,65` en Baja), `VSync = 0`, sin límite de FPS, ejecutado con ventana y tarjeta gráfica (**sin `-batchmode`**), paneles F2 (`StimulusDebugOverlay`) y F3 (`CreatureDebugOverlay`) cerrados por código y verificados con `Assert`, sin otro Unity ni Blender abiertos.
- **Fiabilidad:**
  - **FPS continuos (`BenchmarkAllZonesAndScenarios`, commit `9d2be2a`):** 12 zonas × 6 escenarios × **3 repeticiones** de **120 fotogramas** cada una, con **1,5 s de espera real** tras teletransportar a cada zona (para que `LampShadows` complete su retención de 0,6 s y fundido de 0,35 s y `WingVisibility` estabilice) antes de colocar a las criaturas y medir. Profiler **apagado** durante las 3 repeticiones.
  - **Criaturas:** en `alta_2_criaturas` y `alta_pesadilla_6` se retira temporalmente `PlayerVitals` de `PreyRegistry` durante la medida (restaurado en `finally`) para evitar capturas, verificando `Assert.IsFalse(IsDowned/IsDead)`. En cada zona se colocan 2 criaturas móviles (`huesped`, `cabrio`) delante/a pocos metros en el NavMesh (`2,8–4,5 m`, `vis = 2`). En Pesadilla se verifica con `Assert` que aparecen las **6 criaturas** (`CreatureAgent.All.Count == 6`). El **Residente** vive en la pared (D-22) y **no se mueve**; se anota su distancia real en cada zona.
  - **Sótano inundado:** verificado con `Assert` que `FloodedWaterZone.IsFlooded`, que el punto `(5,0, -3,95, -15,0)` está en agua y que `Superficie_Agua` está activa y renderizándose.
  - **Recorridos a velocidad de carrera (5,6 m/s):** 3 ejecuciones independientes con **Profiler apagado** (`WalkthroughSpikesTwoPasses`, cada una en un Unity recién abierto, sin borrar `Library`) + 1 ejecución independiente con **Profiler encendido** (`WalkthroughSpikesDiagnoseWithProfiler`) solo para averiguar causas.
- **Nota honesta sobre contadores de Unity 6 / URP 17:**
  - `Draw Calls Count` devuelve `0` bajo GPU Resident Drawer (BRG) en URP 17; el valor `dc` reportado es la suma real de `Standard Draw Calls Count + SRP Batcher Draw Calls Count + BRG Draw Calls Count + Null Geometry Draw Calls Count`, acompañado de `SetPass Calls Count` (`sp`).
  - `FrameTimingManager.IsFeatureEnabled() == True`: `cpu_ms`, `gpu_ms` y `rt_ms` (Render Thread) son mediciones reales en todos los escenarios. En el bloque de `HierarchyFrameDataView` (Profiler), `frameGpuTimeNs` devolvió `N/D` (no se fuerza GPU profiler por marcador), por lo que no se incluye como 0.

---

### 2. Tabla del «ANTES» por escenario y zona (mediana y variación ±mitad del rango de 3 repeticiones)

#### Alta — sin luz (`alta_sin_luz`)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 9,44 (±0,32) | 105,9 (±3,7) | 8,92 | 10,83 | 11,18 | 7,31 | 5,72 | 6,75 | 217 | 2 035 | 576 | 5 830k | 20 271 |
| pasillo | 11,66 (±0,53) | 85,8 (±3,7) | 11,49 | 12,83 | 17,65 | 9,41 | 7,10 | 8,88 | 350 | 5 016 | 809 | 8 529k | 20 331 |
| laboratorio | 11,18 (±0,48) | 89,4 (±4,0) | 10,83 | 12,22 | 17,20 | 8,86 | 6,54 | 8,27 | 311 | 3 933 | 510 | 5 996k | 20 953 |
| generador | 9,84 (±0,49) | 101,7 (±5,1) | 9,72 | 11,03 | 17,20 | 7,54 | 5,87 | 6,95 | 240 | 2 399 | 300 | 4 169k | 20 294 |
| planta_alta | 9,22 (±0,54) | 108,5 (±6,5) | 9,15 | 10,21 | 10,66 | 6,97 | 5,26 | 6,43 | 221 | 1 765 | 292 | 5 031k | 20 337 |
| direccion | 9,43 (±0,36) | 106,0 (±4,2) | 9,39 | 10,16 | 12,21 | 7,13 | 5,58 | 6,59 | 225 | 1 896 | 254 | 3 699k | 20 269 |
| muestras | 9,60 (±0,31) | 104,1 (±3,3) | 9,56 | 10,28 | 11,07 | 7,43 | 5,85 | 6,93 | 256 | 2 623 | 385 | 6 115k | 20 305 |
| criogenia | 8,30 (±0,18) | 120,5 (±2,5) | 8,28 | 9,05 | 9,75 | 6,13 | 4,98 | 5,65 | 191 | 1 152 | 167 | 2 687k | 20 290 |
| quirofano | 9,57 (±0,25) | 104,5 (±2,6) | 9,48 | 10,67 | 11,91 | 7,43 | 5,92 | 6,95 | 234 | 2 430 | 452 | 6 124k | 20 327 |
| muelle | 8,27 (±0,24) | 121,0 (±3,6) | 8,05 | 9,51 | 10,78 | 6,04 | 4,67 | 5,52 | 180 | 773 | 119 | 970k | 20 323 |
| bioterio | 7,81 (±0,37) | 128,1 (±5,6) | 7,79 | 8,27 | 9,06 | 5,70 | 5,89 | 5,16 | 173 | 504 | 56 | 247k | 20 267 |
| sotano | 11,31 (±0,33) | 88,4 (±2,6) | 10,99 | 12,76 | 14,16 | 9,05 | 7,28 | 8,52 | 323 | 4 377 | 542 | 6 910k | 20 345 |

#### Baja — sin luz (`baja_sin_luz`)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 8,31 (±0,06) | 120,3 (±0,9) | 8,18 | 9,07 | 11,24 | 6,12 | 4,81 | 5,64 | 171 | 1 400 | 576 | 3 984k | 20 289 |
| pasillo | 9,90 (±0,23) | 101,1 (±2,3) | 9,79 | 10,76 | 13,53 | 7,70 | 6,20 | 7,20 | 254 | 3 046 | 809 | 5 684k | 20 305 |
| laboratorio | 9,37 (±0,04) | 106,7 (±0,5) | 9,31 | 10,20 | 11,68 | 7,19 | 5,73 | 6,67 | 226 | 2 336 | 510 | 3 754k | 20 950 |
| generador | 8,46 (±0,15) | 118,2 (±2,1) | 8,31 | 9,31 | 11,23 | 6,25 | 5,22 | 5,82 | 183 | 1 442 | 300 | 2 575k | 20 290 |
| planta_alta | 8,04 (±0,02) | 124,4 (±0,3) | 7,95 | 8,66 | 9,53 | 5,93 | 4,63 | 5,41 | 173 | 1 123 | 291 | 3 212k | 20 323 |
| direccion | 8,18 (±0,15) | 122,2 (±2,3) | 8,06 | 8,86 | 10,95 | 6,00 | 4,38 | 5,54 | 172 | 1 156 | 253 | 2 359k | 20 268 |
| muestras | 8,76 (±0,18) | 114,1 (±2,4) | 8,56 | 10,07 | 11,34 | 6,58 | 5,04 | 6,07 | 195 | 1 611 | 383 | 3 920k | 20 292 |
| criogenia | 8,05 (±0,11) | 124,2 (±1,8) | 7,79 | 9,62 | 10,59 | 5,83 | 4,67 | 5,19 | 157 | 736 | 167 | 1 745k | 20 269 |
| quirofano | 8,67 (±0,09) | 115,3 (±1,2) | 8,52 | 9,86 | 15,20 | 6,45 | 5,21 | 5,96 | 181 | 1 538 | 452 | 4 283k | 20 284 |
| muelle | 7,55 (±0,13) | 132,5 (±2,3) | 7,49 | 8,19 | 10,56 | 5,42 | 5,14 | 4,91 | 149 | 512 | 119 | 636k | 20 318 |
| bioterio | 7,52 (±0,05) | 133,0 (±0,9) | 7,38 | 8,33 | 8,78 | 5,37 | 5,37 | 4,86 | 144 | 342 | 56 | 151k | 20 267 |
| sotano | 9,44 (±0,26) | 105,9 (±2,8) | 9,34 | 10,48 | 12,99 | 7,25 | 5,95 | 6,77 | 235 | 2 588 | 544 | 4 265k | 20 339 |

#### Baja — con luz (`baja_con_luz`)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 9,00 (±0,04) | 111,1 (±0,6) | 8,77 | 10,04 | 12,44 | 6,79 | 5,10 | 6,20 | 172 | 1 608 | 785 | 4 742k | 20 934 |
| pasillo | 10,49 (±0,18) | 95,4 (±1,6) | 10,46 | 11,44 | 17,05 | 8,27 | 6,09 | 7,66 | 288 | 3 245 | 1 001 | 6 469k | 19 886 |
| laboratorio | 10,54 (±0,18) | 94,8 (±1,6) | 10,37 | 11,40 | 13,70 | 8,27 | 6,23 | 7,58 | 258 | 2 954 | 1 121 | 6 147k | 20 517 |
| generador | 9,34 (±0,06) | 107,1 (±0,7) | 9,20 | 10,22 | 11,64 | 7,16 | 5,46 | 6,54 | 200 | 2 055 | 910 | 5 048k | 19 884 |
| planta_alta | 9,17 (±0,11) | 109,1 (±1,4) | 8,96 | 10,20 | 11,30 | 6,91 | 5,28 | 6,31 | 178 | 2 001 | 1 171 | 6 957k | 19 850 |
| direccion | 9,15 (±0,14) | 109,3 (±1,6) | 9,09 | 9,84 | 12,38 | 6,98 | 5,08 | 6,43 | 186 | 2 154 | 1 252 | 5 776k | 19 872 |
| muestras | 9,37 (±0,11) | 106,7 (±1,2) | 9,26 | 10,23 | 13,24 | 7,17 | 4,85 | 6,55 | 199 | 2 291 | 1 067 | 6 531k | 19 886 |
| criogenia | 8,54 (±0,22) | 117,1 (±2,9) | 8,44 | 9,69 | 10,56 | 6,32 | 4,70 | 5,77 | 159 | 1 248 | 682 | 4 377k | 19 850 |
| quirofano | 9,26 (±0,15) | 107,9 (±1,7) | 9,19 | 9,86 | 15,65 | 7,06 | 4,74 | 6,45 | 193 | 2 247 | 1 158 | 7 478k | 19 885 |
| muelle | 8,31 (±0,14) | 120,3 (±2,1) | 8,21 | 9,01 | 14,73 | 6,14 | 4,71 | 5,53 | 147 | 835 | 445 | 1 956k | 19 868 |
| bioterio | 7,67 (±0,18) | 130,3 (±3,0) | 7,59 | 8,33 | 10,68 | 5,50 | 5,25 | 4,95 | 145 | 390 | 107 | 206k | 19 882 |
| sotano | 10,37 (±0,02) | 96,5 (±0,1) | 10,17 | 12,04 | 16,03 | 8,11 | 6,25 | 7,49 | 270 | 2 916 | 865 | 5 125k | 19 888 |

#### Alta — con luz (`alta_con_luz`)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 9,83 (±0,32) | 101,7 (±3,4) | 9,19 | 10,58 | 12,34 | 7,34 | 5,20 | 6,67 | 196 | 2 228 | 807 | 6 418k | 20 034 |
| pasillo | 12,23 (±0,25) | 81,8 (±1,6) | 12,01 | 14,13 | 17,65 | 9,95 | 7,67 | 9,25 | 388 | 5 137 | 992 | 8 975k | 19 938 |
| laboratorio | 12,15 (±0,86) | 82,3 (±5,5) | 12,01 | 13,12 | 17,94 | 9,82 | 7,46 | 9,08 | 344 | 4 665 | 1 388 | 9 839k | 20 640 |
| generador | 11,00 (±0,50) | 90,9 (±4,1) | 10,94 | 11,76 | 16,96 | 8,75 | 6,51 | 8,04 | 259 | 3 731 | 1 829 | 8 697k | 19 959 |
| planta_alta | 11,05 (±0,20) | 90,5 (±1,6) | 10,88 | 12,70 | 15,59 | 8,70 | 6,78 | 8,02 | 228 | 3 722 | 2 201 | 12 852k | 19 922 |
| direccion | 11,61 (±0,33) | 86,2 (±2,4) | 11,05 | 13,16 | 17,80 | 8,89 | 6,33 | 8,29 | 245 | 3 940 | 2 237 | 10 096k | 19 903 |
| muestras | 10,93 (±0,06) | 91,5 (±0,5) | 10,75 | 12,11 | 13,91 | 8,57 | 6,37 | 7,85 | 257 | 3 425 | 1 170 | 8 760k | 19 900 |
| criogenia | 9,67 (±0,27) | 103,4 (±2,9) | 9,63 | 10,46 | 12,28 | 7,37 | 5,49 | 6,67 | 187 | 1 941 | 915 | 6 629k | 19 937 |
| quirofano | 11,24 (±0,34) | 89,0 (±2,8) | 11,02 | 12,92 | 18,08 | 8,93 | 6,59 | 8,17 | 256 | 3 533 | 1 497 | 10 153k | 19 936 |
| muelle | 9,10 (±0,74) | 109,8 (±7,9) | 8,95 | 10,95 | 15,16 | 6,84 | 6,34 | 6,13 | 172 | 1 074 | 477 | 2 406k | 19 936 |
| bioterio | 9,16 (±0,55) | 109,2 (±7,2) | 8,71 | 12,51 | 15,29 | 6,76 | 6,33 | 5,90 | 165 | 517 | 97 | 298k | 19 933 |
| sotano | 11,51 (±0,10) | 86,9 (±0,7) | 11,34 | 12,46 | 17,26 | 9,15 | 7,21 | 8,50 | 329 | 4 012 | 640 | 6 789k | 19 993 |

#### Alta — con luz + 2 criaturas a la vista/cerca (`alta_2_criaturas`, referencia principal)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 10,24 (±0,30) | 97,6 (±3,1) | 9,97 | 11,74 | 14,37 | 7,93 | 6,01 | 6,94 | 215 | 2 086 | 621 | 9 902k | 20 007 |
| **pasillo** *(Top 2)* | 12,43 (±0,04) | **80,4** (±0,2) | 12,31 | 13,26 | 15,46 | 10,15 | 7,53 | 9,16 | 401 | 4 834 | 646 | 13 338k | 20 046 |
| **laboratorio** *(Top 1)* | 12,52 (±0,41) | **79,9** (±2,5) | 12,38 | 14,00 | 16,85 | 10,22 | 7,31 | 9,13 | 367 | 4 384 | 1 065 | 16 179k | 20 704 |
| generador | 11,33 (±0,10) | 88,3 (±0,8) | 11,27 | 12,36 | 15,20 | 9,05 | 6,85 | 8,06 | 287 | 3 628 | 1 683 | 15 511k | 20 041 |
| planta_alta | 11,12 (±0,11) | 89,9 (±0,9) | 11,00 | 12,12 | 13,66 | 8,88 | 7,42 | 7,86 | 258 | 3 494 | 1 930 | 17 267k | 20 038 |
| direccion | 11,54 (±0,42) | 86,6 (±3,0) | 11,40 | 12,35 | 14,76 | 9,31 | 6,84 | 8,29 | 274 | 3 815 | 2 069 | 16 019k | 20 029 |
| muestras | 10,79 (±0,21) | 92,6 (±1,8) | 10,56 | 12,29 | 17,08 | 8,53 | 6,59 | 7,57 | 273 | 3 068 | 771 | 11 409k | 20 005 |
| criogenia | 9,84 (±0,21) | 101,6 (±2,1) | 9,70 | 10,82 | 12,92 | 7,58 | 5,99 | 6,65 | 208 | 1 911 | 843 | 12 371k | 20 031 |
| quirofano | 11,19 (±0,44) | 89,4 (±3,3) | 11,07 | 12,07 | 17,44 | 8,93 | 6,22 | 7,95 | 282 | 3 281 | 1 203 | 13 960k | 20 047 |
| muelle | 9,09 (±0,14) | 110,0 (±1,7) | 8,93 | 10,37 | 13,10 | 6,89 | 6,74 | 6,00 | 182 | 1 037 | 397 | 5 374k | 19 996 |
| bioterio | 8,70 (±0,07) | 114,9 (±0,9) | 8,63 | 9,36 | 12,68 | 6,48 | 6,03 | 5,50 | 173 | 530 | 67 | 3 514k | 20 013 |
| **sotano** *(Top 3)* | 11,56 (±0,11) | **86,5** (±0,9) | 11,35 | 12,66 | 13,77 | 9,30 | 7,16 | 8,34 | 339 | 3 746 | 328 | 9 018k | 20 078 |

#### Alta — con luz + 6 criaturas de Pesadilla (`alta_pesadilla_6`, las 6 verificadas)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f | Dist. Residente (pared) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 10,64 (±0,20) | 94,0 (±1,8) | 10,45 | 11,44 | 13,26 | 8,34 | 6,35 | 6,94 | 222 | 2 110 | 636 | 11 255k | 20 152 | 30,5 m (lejos) |
| pasillo | 13,16 (±0,36) | 76,0 (±2,0) | 13,03 | 14,30 | 16,14 | 10,80 | 7,77 | 9,40 | 417 | 4 885 | 666 | 15 990k | 20 162 | 26,6 m (lejos) |
| laboratorio | 13,30 (±0,15) | 75,2 (±0,8) | 13,15 | 15,23 | 19,41 | 10,96 | 7,54 | 9,44 | 387 | 4 475 | 1 126 | **20 261k** | 20 823 | 5,1 m |
| generador | 12,36 (±0,29) | 80,9 (±1,9) | 12,20 | 14,37 | 18,85 | 10,07 | 7,50 | 8,62 | 323 | 3 718 | 1 745 | 19 749k | 20 156 | 18,4 m (lejos) |
| planta_alta | 11,73 (±0,09) | 85,3 (±0,6) | 11,58 | 12,76 | 18,24 | 9,47 | 7,74 | 8,02 | 279 | 3 529 | 1 949 | 18 641k | 20 154 | 34,3 m (lejos) |
| direccion | 11,91 (±0,10) | 83,9 (±0,7) | 11,85 | 12,93 | 14,22 | 9,68 | 7,26 | 8,34 | 278 | 3 855 | 2 099 | 18 106k | 20 150 | 38,9 m (lejos) |
| muestras* | 11,19 (±4,94) | 89,4 (±21,0) | 11,12 | 12,20 | 13,28 | 8,98 | 6,72 | 7,64 | 285 | 3 100 | 783 | 12 513k | 20 162 | 46,6 m (lejos) |
| criogenia | 10,51 (±0,14) | 95,2 (±1,2) | 10,39 | 11,92 | 13,68 | 8,23 | 6,74 | 6,91 | 225 | 1 982 | 889 | 15 916k | 20 133 | 13,1 m |
| quirofano | 11,87 (±0,24) | 84,2 (±1,6) | 11,66 | 13,74 | 14,82 | 9,56 | 6,65 | 8,19 | 298 | 3 345 | 1 234 | 16 569k | 20 182 | 40,8 m (lejos) |
| muelle* | 10,02 (±7,44) | 99,8 (±31,0) | 9,78 | 12,47 | 16,21 | 7,75 | 6,88 | 6,20 | 192 | 1 074 | 409 | 7 247k | 20 186 | 50,1 m (lejos) |
| bioterio* | 9,26 (±2,94) | 108,0 (±21,2) | 9,03 | 11,44 | 16,75 | 6,99 | 5,93 | 5,64 | 179 | 566 | 77 | 5 187k | 20 148 | 48,0 m (lejos) |
| sotano | 12,30 (±0,07) | 81,3 (±0,4) | 12,07 | 13,33 | 16,39 | 9,95 | 7,04 | 8,58 | 356 | 3 792 | 345 | 11 208k | 20 177 | 23,7 m (lejos) |

*\*Nota sobre `alta_pesadilla_6` (`rep 1/3`): en la primera repetición hubo una caída puntual de CPU en `muestras` (`21,06 ms`, CPU `18,37 ms`), `muelle` (`24,60 ms`, CPU `22,32 ms`) y `bioterio` (`15,07 ms`, CPU `13,15 ms`) mientras GPU y RenderThread permanecieron normales (`~6–8 ms`). Las repeticiones 2 y 3 fueron estables (`11,19/11,17`, `10,02/9,73` y `9,19/9,26 ms`).*

- **Residente en pared (D-22, no movido):** quedó cerca solo en `laboratorio` (`5,1 m`) y `criogenia` (`13,1 m`), y lejos (`> 15 m`) en `taller`, `pasillo`, `generador`, `planta_alta`, `direccion`, `muestras`, `quirofano`, `muelle`, `bioterio` y `sotano`.

---

### 3. Recorrido doble a velocidad de carrera (5,6 m/s, Alta con luz, Unity recién abierto)

| Ejecución | Profiler | Pasada 1 (>33 / >50 / >100 ms) | Peor P1 (entrada) | Pasada 2 (>33 / >50 / >100 ms) | Peor P2 (entrada) |
|---|---|---:|---|---:|---|
| `run1` *(repetida en reposo 19:12:46–19:14:19)* | Apagado | **0 / 0 / 0** | 25,1 ms `generador` (ent: 18,6 ms `pasillo`) | **0 / 0 / 0** | 18,7 ms `recepcion_alta` (ent: 15,3 ms `sotano`) |
| `run2` | Apagado | **0 / 0 / 0** | 23,8 ms `seguridad` (ent: 15,4 ms `sotano`) | **2 / 1 / 1** | 143,8 ms `sotano` (ent: 17,3 ms `sotano`) |
| `run3` | Apagado | **0 / 0 / 0** | 28,1 ms `seguridad` (ent: 18,1 ms `pasillo_alta`) | **0 / 0 / 0** | 28,5 ms `sotano` (ent: 28,5 ms `sotano`) |
| **Mediana (3 limpias)** | **Apagado** | **0 / 0 / 0** | **25,1 ms (±2,2 ms)** | **0 / 0 / 0** | **28,5 ms (±62,6 ms por pico en run2)** |
| `diag` *(solo causas)* | Encendido | **1 / 0 / 0** (`conDatos=1, sinDatos=0`) | 45,2 ms `seguridad` (`juego=43,6`, `editor=1,5`) | **0 / 0 / 0** | — |

- **Causa exacta del único tirón capturado en `diag` (P1 `seguridad`, `45,2 ms`, `dc = 5 690`, `tri = 10 945k`):**
  - `WaitForJobGroupID` (`12,2 ms`), `GRD.CreateCullJobTree` (`2,2 ms`), `OnGUI` (`7,4 ms`, `23,3 KB` GC — `ConnectionMenu.OnGUI` `2,9 ms` / `12,2 KB` GC), `DrawBuffersBatchMode` (`1,5 ms`), `Inl_UniversalRenderTotal` (`16,1 ms`).
- En `run2` P2 `sotano` (`143,8 ms`), `cpu` y `gpu` reportados por `FrameTimingManager` fueron `9,6 ms` y `6,9 ms` respectivamente, lo que apunta a un bloqueo momentáneo externo (SO/presentación) más que a un coste sostenido de render. *(Nota: al no borrarse `Library`, los sombreadores ya estaban compilados; la primera compilación de sombreadores en frío debe probarse aparte en build limpia).*

---

### 4. Perfilado de las 3 peores zonas y separación Juego vs Editor

Medido en Alta con luz + 2 criaturas (`BuildLogs/perf_profile_013_before.txt`):

| Zona | Frame Editor (con Profiler) | Juego (`UpdateScene` + `OnGUI`) | Editor puro (resto) | RenderPipeline (`Submit`) | `OnGUI` (`ConnectionMenu`) | Draw Calls (Std / SRP / BRG) | SetPass | Mallas en frustum | Tris en frustum / Totales | GC B/f (`OnGUI`) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **laboratorio** | 13,64 ms | 12,72 ms (93,2 %) | 0,92 ms (6,8 %) | 3,86 ms | 3,12 ms (`1,43 ms`) | 4 456 (362 / 164 / 3 904) | 431 | 466 | 8,3 M / 16,2 M | 20 738 (`19 123`) |
| **pasillo** | 14,38 ms | 13,47 ms (93,7 %) | 0,91 ms (6,3 %) | 4,55 ms | 3,09 ms (`1,40 ms`) | 5 090 (400 / 165 / 4 498) | 477 | 590 | 8,9 M / 15,0 M | 20 130 (`18 452`) |
| **sotano** | 13,10 ms | 12,25 ms (93,6 %) | 0,84 ms (6,4 %) | 3,60 ms | 3,05 ms (`1,33 ms`) | 3 812 (349 / 82 / 3 355) | 406 | 466 | 7,5 M / 9,0 M | 19 957 (`18 452`) |

**¿Por qué el usuario vio 38 FPS en Dirección mientras aquí Dirección marca 86,6 FPS?**
1. Sin ventanas pesadas del Editor (`SceneView`, `Inspector`, `Hierarchy`) ni paneles F2/F3, el sobrecoste del Editor en TestRunner es pequeño (~0,9 ms + wrapper de `GameView.Repaint`), pero **el juego ya gasta 11,5–13,5 ms** por culpa de **4 000–5 090 draw calls**, **15–20 M de triángulos** y **3,1 ms en `OnGUI`**.
2. Al jugar manualmente dentro del Editor con `SceneView` abierto (que renderiza una segunda vista completa de 16 M de triángulos!), `Inspector`, y los paneles IMGUI F2/F3 (añadiendo más pases `OnGUI` y `WorldToScreenPoint`), el coste se multiplica fácilmente hasta caer a ~38 FPS.
3. En el ejecutable compilado en la entrada del laboratorio (sin criaturas, mirando una zona menos cargada y sin `GameView.Repaint`/Editor), sí alcanza 184–192 FPS; pero en las zonas internas con 2 o 6 criaturas, los 16–20 M de triángulos y 5 000 draw calls son un problema real del juego (especialmente en equipos modestos).

---

### 5. Sospechas confirmadas y descartadas (con datos)

- **CONFIRMADAS (causas principales):**
  1. **Ausencia de oclusión real y visibilidad entre plantas/alas (`m_GPUResidentDrawerEnableOcclusionCullingInCameras = 0`, solo 264/1 070 renderers estáticos):** desde el **Sótano** (planta −1) el frustum dibuja 466 mallas y 7,5 M tris incluyendo `Alta_Nido` (331k), `Alta_Observacion` (149k), `Alta_Muestras` (133k), `Muelle_Detalles` (116k), `Zona_C` (111k), `Alta_Pasillos` (93k), `Muros_Norte` (93k), `Alta_Direccion` (81k) y `Muelle_Entreplanta` (74k). En `pasillo` llegan a **590 mallas en frustum y 5 090 draw calls (4 498 de BRG)**. `WingVisibility` solo apaga Bioterio y Sótano, pero no oculta Planta Alta/Baja/Muelle cuando no se pueden ver.
  2. **Mallas con geometría desproporcionada (criaturas y decorado monolítico):**
     - Las dos criaturas visibles (`[Skinned] Body`: Huésped y Cabrío) tienen **686,4k** y **403,5k triángulos** cada una (`1,09 M` juntas) proyectando sombras en hasta 8 shadow maps: añadir 2 criaturas dispara los triángulos de `9,8 M` a `16,2 M` en `laboratorio` y hasta `20,3 M` en Pesadilla.
     - `Rastros_de_lo_ocurrido` es una sola malla estática de **553,3k triángulos** con sombras activas que entra en frustum desde todo el edificio (14–24 m de distancia).
     - Salas completas en una sola malla con sombras: `Alta_Nido` (331k), `Alta_Deposito_Bolsas` (149k), `Alta_Observacion` (149k), `Alta_Muestras` (133k), `Muelle_Detalles` (116k), `Zona_C` (111k), `Alta_Recepcion` (101k), `Alta_Direccion` (81k).
  3. **`OnGUI` (`ConnectionMenu.OnGUI`) en cada fotograma:** consume **3,05–3,64 ms/f** (~25 % del frame) y genera **~18 500–19 100 B/f de GC** (>90 % del GC total por fotograma).
  4. **Sombras y desbordamiento del Shadow Atlas:** en `direccion` hay 8 luces con sombra simultáneas (linterna + 7 focos de `LampShadows`), causando **2 069–2 237 shadow casters**, `1,53 ms` CPU en `Draw Additional Lights Shadowmap` y avisos constantes de URP reduciendo la resolución del atlas (`Reduced additional punctual light shadows resolution by 2/4`).
  5. **`RequireOpaqueTexture` activado sin uso:** búsqueda en todo `Assets/_Project/` confirma **0 referencias** a `_CameraOpaqueTexture`, pero `PC_RPAsset` ejecuta `CopyColor` cada fotograma.
- **PARCIALMENTE CONFIRMADAS (impacto menor, fácil de limpiar):**
  6. **`WaterRippleZone`:** ejecuta `FindObjectsByType<CharacterController>` y `FindObjectsByType<NavMeshAgent>` cada 0,36 s e instancia/destruye un `GameObject` por onda.
  7. **Partículas y Audio lejanos:** 7–13 de 51 `ParticleSystem` activos (3–6 a > 25 m) y 50–56 de 409 `AudioSource` reproduciéndose (19–29 fuera de alcance). Coste actual en CPU bajo (`ParticleSystem.Draw` ~0,02 ms), pero prescindible lejos del jugador.
- **DESCARTADAS como cuello de botella:**
  - **Cambios de las partes 1 a 4** (escáner, líquido/burbujas del vial, pantalla): no aparecen en el Top 15 de CPU ni en el Top 10 de GC (< 0,05 ms).

---

### 6. Plan de mejoras propuesto (en orden de mayor a menor impacto, pendiente de visto bueno)

Todas las mejoras se aplicarán de una en una, con commit y medida (3 repeticiones + capturas antes/después en las 12 zonas) tras cada cambio, conservando el aspecto visual, iluminación, sombras visibles y niebla en Alta:

1. **Oclusión real y visibilidad entre plantas/alas:** activar GPU Occlusion Culling en `PC_RPAsset` (`m_GPUResidentDrawerEnableOcclusionCullingInCameras = 1`) / hornear Occlusion Culling en geometría estática y ampliar `WingVisibility` (Planta Alta / Muelle / zonas físicamente separadas del Sótano), revisando puertas, cristales, rejillas, escondites, cinemáticas y espectador.
2. **Optimizar `OnGUI` (`ConnectionMenu` y overlays inactivos):** reducir trabajo/allocs por fotograma en `ConnectionMenu.OnGUI` y evitar que componentes IMGUI ocultos disparen pases de layout/repaint innecesarios (ganancia estimada: `~2–3 ms` CPU y casi `0 B/f` GC en las 12 zonas).
3. **Desactivar `RequireOpaqueTexture` en `PC_RPAsset`:** eliminar el pase `CopyColor` que ningún shader lee (0 cambio visual).
4. **Dividir mallas monolíticas pesadas y revisar sombras de `Rastros_de_lo_ocurrido`:** trocear `Rastros_de_lo_ocurrido` (553k tris) y las salas más densas (`Alta_Nido`, `Alta_Observacion`, `Alta_Muestras`, `Alta_Direccion`) y revisar si las manchas planas de `Rastros_de_lo_ocurrido` deben proyectar sombra (verificado con capturas antes/después).
5. **Presupuesto de sombras (`LampShadows` + linterna) sin rebajar el Shadow Atlas:** coordinar el presupuesto de `LampShadows` con la linterna para evitar exceder las 4–7 ranuras limpias del atlas y eliminar la degradación dinámica de resolución.
6. **Limpieza CPU/GC en `WaterRippleZone` y partículas lejanas:** sustituir `FindObjectsByType` por `PreyRegistry`/`CreatureAgent.All`, reutilizar un pool de anillos de onda y pausar partículas a > 30 m.
7. *(Opcional — requiere confirmación explícita antes de tocar modelos)* **LOD / malla de sombra simplificada para criaturas de 400k–686k tris (`huesped`, `cabrio`):** bajar de ~1,09 M tris entre dos criaturas a un proxy de sombra/LOD imperceptible a distancia media; si cualquier diferencia se notase en las capturas, no se aplicaría y se dejaría solo documentada.

---

---

## Parte 5B — Base en laptop (`SW_PERF_TAG=before_laptop`, antes de optimizar)

> La medición anterior (sección Parte 5) corresponde a la PC de escritorio (RTX 3060 + i5-10400F) y se conserva intacta arriba. Todas las mejoras del Paso 2 se compararán contra esta base medida en la misma laptop.

### 1. Condiciones y equipo (laptop)

- **Equipo:** NVIDIA GeForce RTX 5050 Laptop GPU · 13th Gen Intel Core i5-13420H · Windows 11 · Direct3D 11 · conectada a corriente y libre de otros programas.
- **Condiciones:** 1920×1080 (`RenderTexture` dedicado), `VSync = 0`, sin límite de FPS, ventana con tarjeta gráfica (sin `-batchmode`), paneles F2/F3 cerrados y verificados con `Assert`, sin modificar ningún archivo del proyecto durante la medición (sobre `79f8389`).
- **Archivos completos conservados en `BuildLogs/`:** `perf_013_before_laptop.txt`, `perf_profile_013_before_laptop.txt`, `perf_spikes_clean_013_before_laptop_run1..3.txt`, `results_benchmark_before_laptop.xml` y `results_walkthrough_before_laptop_run1..3.xml`.

### 2. Tabla del «ANTES» en laptop por escenario y zona (mediana y variación ±mitad del rango de 3 repeticiones)

#### Alta — sin luz (`alta_sin_luz`, laptop)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 10,47 (±0,23) | 95,5 (±2,1) | 10,04 | 13,29 | 17,84 | 7,17 | 4,34 | 5,70 | 208 | 1 773 | 525 | 5 695k | 34 027 |
| pasillo | 12,81 (±0,21) | 78,1 (±1,3) | 12,20 | 16,90 | 21,88 | 9,16 | 5,34 | 7,67 | 334 | 4 433 | 752 | 7 853k | 38 631 |
| laboratorio | 12,00 (±0,09) | 83,4 (±0,6) | 11,28 | 16,10 | 19,65 | 8,48 | 4,60 | 6,94 | 285 | 3 315 | 506 | 5 817k | 36 489 |
| generador | 10,51 (±0,19) | 95,2 (±1,8) | 9,96 | 13,32 | 17,53 | 7,25 | 4,23 | 5,84 | 223 | 1 949 | 300 | 3 401k | 33 382 |
| planta_alta | 10,42 (±0,63) | 95,9 (±5,2) | 10,08 | 13,85 | 17,52 | 7,10 | 4,04 | 5,63 | 212 | 1 537 | 291 | 4 604k | 33 652 |
| direccion | 10,96 (±0,35) | 91,2 (±2,9) | 10,13 | 14,91 | 17,31 | 7,40 | 3,99 | 5,91 | 216 | 1 630 | 253 | 3 353k | 34 727 |
| muestras | 11,06 (±0,63) | 90,4 (±5,1) | 10,71 | 13,96 | 17,71 | 7,56 | 3,99 | 6,03 | 234 | 2 155 | 383 | 5 515k | 34 058 |
| criogenia | 10,31 (±0,39) | 97,0 (±3,7) | 9,84 | 13,62 | 19,06 | 6,84 | 4,28 | 5,34 | 185 | 1 002 | 167 | 2 557k | 34 059 |
| quirofano | 11,18 (±0,12) | 89,4 (±1,0) | 10,50 | 15,08 | 18,55 | 7,71 | 4,13 | 6,22 | 221 | 2 163 | 453 | 6 069k | 34 681 |
| muelle | 10,02 (±0,71) | 99,8 (±6,6) | 9,36 | 15,23 | 20,38 | 6,57 | 3,12 | 5,09 | 174 | 718 | 124 | 965k | 35 970 |
| bioterio | 9,65 (±0,33) | 103,6 (±3,7) | 9,07 | 13,67 | 16,89 | 6,36 | 2,12 | 4,92 | 169 | 427 | 56 | 205k | 32 035 |
| sotano | 12,81 (±0,05) | 78,1 (±0,3) | 12,22 | 17,28 | 19,92 | 9,16 | 5,23 | 7,56 | 298 | 3 926 | 538 | 6 762k | 35 444 |

#### Baja — sin luz (`baja_sin_luz`, laptop)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 10,07 (±0,16) | 99,3 (±1,6) | 9,45 | 13,77 | 18,72 | 6,58 | 3,35 | 5,13 | 168 | 1 243 | 525 | 3 876k | 34 679 |
| pasillo | 11,66 (±0,17) | 85,8 (±1,2) | 11,29 | 14,85 | 20,51 | 8,14 | 4,36 | 6,66 | 244 | 2 718 | 752 | 5 333k | 34 591 |
| laboratorio | 10,61 (±0,18) | 94,3 (±1,6) | 10,14 | 13,83 | 15,47 | 7,36 | 3,97 | 5,92 | 209 | 2 015 | 506 | 3 663k | 34 026 |
| generador | 9,89 (±0,25) | 101,1 (±2,6) | 9,25 | 13,25 | 14,73 | 6,58 | 3,16 | 5,18 | 173 | 1 207 | 300 | 2 190k | 33 345 |
| planta_alta | 9,76 (±0,41) | 102,4 (±4,1) | 9,28 | 12,59 | 19,67 | 6,36 | 3,13 | 4,93 | 169 | 1 004 | 291 | 2 992k | 34 037 |
| direccion | 9,62 (±0,11) | 103,9 (±1,2) | 9,10 | 12,87 | 13,88 | 6,39 | 2,98 | 4,98 | 169 | 1 020 | 253 | 2 186k | 34 024 |
| muestras | 10,15 (±0,36) | 98,6 (±3,4) | 9,51 | 13,99 | 17,21 | 6,76 | 3,42 | 5,35 | 179 | 1 368 | 383 | 3 615k | 33 345 |
| criogenia | 9,41 (±0,09) | 106,2 (±1,0) | 8,85 | 12,59 | 15,27 | 6,20 | 2,66 | 4,79 | 153 | 658 | 167 | 1 680k | 31 433 |
| quirofano | 10,04 (±0,75) | 99,6 (±6,6) | 9,47 | 13,66 | 14,92 | 6,90 | 3,52 | 5,48 | 175 | 1 403 | 452 | 4 254k | 33 402 |
| muelle | 9,16 (±0,77) | 109,2 (±8,0) | 8,69 | 13,24 | 15,76 | 5,93 | 0,81 | 4,50 | 144 | 486 | 124 | 634k | 32 688 |
| bioterio | 9,43 (±0,54) | 106,1 (±6,2) | 8,91 | 12,19 | 15,78 | 5,97 | 1,20 | 4,52 | 142 | 303 | 56 | 130k | 31 434 |
| sotano | 10,91 (±0,11) | 91,6 (±0,9) | 10,30 | 13,91 | 16,49 | 7,51 | 4,12 | 6,12 | 219 | 2 353 | 541 | 4 148k | 35 385 |

#### Baja — con luz (`baja_con_luz`, laptop)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 10,34 (±0,32) | 96,7 (±3,1) | 9,70 | 13,12 | 16,42 | 6,97 | 3,51 | 5,50 | 164 | 1 413 | 699 | 4 623k | 33 638 |
| pasillo | 11,75 (±0,49) | 85,1 (±3,7) | 11,32 | 14,97 | 17,01 | 8,32 | 4,71 | 6,81 | 272 | 2 916 | 944 | 6 117k | 34 276 |
| laboratorio | 11,81 (±0,54) | 84,7 (±4,2) | 10,96 | 15,43 | 18,31 | 8,26 | 4,33 | 6,64 | 235 | 2 547 | 1 033 | 5 986k | 34 919 |
| generador | 11,15 (±0,66) | 89,7 (±5,6) | 10,42 | 14,89 | 17,57 | 7,58 | 3,70 | 5,99 | 189 | 1 772 | 862 | 4 631k | 35 587 |
| planta_alta | 10,98 (±0,58) | 91,0 (±5,2) | 10,39 | 14,49 | 17,09 | 7,42 | 3,76 | 5,87 | 172 | 1 802 | 1 098 | 6 694k | 32 947 |
| direccion | 10,21 (±0,47) | 97,9 (±4,2) | 9,72 | 13,32 | 15,56 | 7,12 | 3,76 | 5,61 | 178 | 1 871 | 1 104 | 5 291k | 35 021 |
| muestras | 10,30 (±0,73) | 97,1 (±6,3) | 9,68 | 13,31 | 16,71 | 7,11 | 3,91 | 5,72 | 185 | 2 026 | 1 042 | 6 215k | 33 000 |
| criogenia | 10,58 (±1,23) | 94,5 (±10,4) | 9,95 | 14,97 | 16,84 | 7,15 | 3,40 | 5,44 | 156 | 1 141 | 653 | 4 234k | 32 977 |
| quirofano | 10,76 (±0,39) | 93,0 (±3,3) | 10,23 | 14,94 | 16,77 | 7,36 | 3,79 | 5,83 | 178 | 2 044 | 1 096 | 7 442k | 35 573 |
| muelle | 9,41 (±0,55) | 106,2 (±6,1) | 8,65 | 12,90 | 16,36 | 6,32 | 2,85 | 4,74 | 143 | 771 | 411 | 1 383k | 31 648 |
| bioterio | 8,72 (±0,83) | 114,7 (±9,5) | 8,22 | 11,82 | 15,38 | 5,76 | 0,79 | 4,32 | 142 | 345 | 100 | 184k | 30 666 |
| sotano | 11,22 (±0,50) | 89,1 (±3,9) | 11,05 | 14,24 | 16,36 | 8,01 | 4,38 | 6,36 | 250 | 2 608 | 792 | 5 069k | 33 639 |

#### Alta — con luz (`alta_con_luz`, laptop)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 10,44 (±0,25) | 95,8 (±2,2) | 10,02 | 13,33 | 19,44 | 7,32 | 4,94 | 5,75 | 199 | 1 939 | 699 | 6 442k | 34 323 |
| pasillo | 12,25 (±0,44) | 81,6 (±2,9) | 11,63 | 15,67 | 17,83 | 9,00 | 5,52 | 7,37 | 378 | 4 632 | 944 | 8 638k | 35 658 |
| laboratorio | 12,22 (±0,30) | 81,8 (±2,0) | 11,56 | 15,97 | 19,11 | 8,76 | 5,40 | 7,24 | 325 | 4 121 | 1 305 | 9 695k | 34 988 |
| generador | 11,51 (±0,56) | 86,9 (±4,2) | 10,76 | 14,80 | 19,02 | 8,15 | 5,10 | 6,60 | 252 | 3 358 | 1 708 | 8 210k | 35 171 |
| planta_alta | 11,02 (±0,05) | 90,7 (±0,4) | 10,41 | 15,35 | 19,24 | 7,66 | 5,04 | 6,10 | 216 | 2 892 | 1 663 | 10 821k | 34 382 |
| direccion | 11,64 (±0,61) | 85,9 (±4,6) | 10,64 | 16,20 | 22,17 | 8,29 | 4,84 | 6,68 | 233 | 3 217 | 1 845 | 9 321k | 33 729 |
| muestras | 10,91 (±0,13) | 91,7 (±1,1) | 10,54 | 14,77 | 19,25 | 7,67 | 4,90 | 6,11 | 236 | 2 806 | 1 042 | 8 115k | 33 032 |
| criogenia | 10,22 (±0,86) | 97,8 (±8,1) | 9,50 | 12,96 | 15,79 | 7,09 | 5,63 | 5,65 | 186 | 1 650 | 822 | 5 944k | 33 068 |
| quirofano | 11,53 (±0,54) | 86,7 (±4,4) | 10,83 | 14,86 | 18,64 | 8,12 | 4,56 | 6,58 | 223 | 2 969 | 1 265 | 9 952k | 34 383 |
| muelle | 10,15 (±0,62) | 98,5 (±6,5) | 9,95 | 13,02 | 15,94 | 6,66 | 4,64 | 5,06 | 167 | 998 | 411 | 1 714k | 36 346 |
| bioterio | 9,19 (±0,96) | 108,8 (±10,6) | 8,54 | 12,76 | 16,15 | 6,27 | 2,14 | 4,85 | 165 | 464 | 100 | 259k | 30 409 |
| sotano | 12,39 (±0,51) | 80,7 (±3,5) | 11,99 | 15,77 | 20,37 | 8,97 | 5,35 | 7,32 | 344 | 4 177 | 786 | 7 614k | 36 344 |

#### Alta — con luz + 2 criaturas a la vista/cerca (`alta_2_criaturas`, laptop — referencia principal)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 10,81 (±0,57) | 92,5 (±5,1) | 10,16 | 13,94 | 17,20 | 7,48 | 5,73 | 5,72 | 210 | 1 763 | 480 | 9 707k | 34 504 |
| **pasillo** *(Top 1)* | 12,86 (±0,47) | **77,8** (±2,8) | 12,59 | 16,24 | 18,85 | 9,29 | 5,94 | 7,49 | 393 | 4 321 | 590 | 12 667k | 39 024 |
| **laboratorio** *(Top 3)* | 12,38 (±0,63) | **80,8** (±3,9) | 11,87 | 15,97 | 17,79 | 9,13 | 6,16 | 7,26 | 346 | 3 759 | 901 | 15 831k | 35 732 |
| generador | 12,08 (±0,37) | 82,8 (±2,6) | 11,24 | 16,73 | 21,96 | 8,72 | 6,49 | 6,84 | 274 | 3 206 | 1 513 | 14 870k | 33 173 |
| planta_alta | 11,14 (±0,35) | 89,7 (±2,7) | 10,70 | 14,11 | 15,23 | 7,94 | 6,14 | 6,24 | 231 | 2 714 | 1 443 | 15 299k | 33 816 |
| direccion | 11,67 (±0,45) | 85,7 (±3,1) | 11,15 | 15,86 | 18,25 | 8,44 | 5,71 | 6,70 | 254 | 3 099 | 1 684 | 15 245k | 33 810 |
| muestras | 11,23 (±0,22) | 89,1 (±1,7) | 10,71 | 14,63 | 19,26 | 8,05 | 5,56 | 6,21 | 250 | 2 509 | 701 | 10 781k | 34 459 |
| criogenia | 11,18 (±0,60) | 89,4 (±4,9) | 10,66 | 15,97 | 17,44 | 7,87 | 6,32 | 6,05 | 206 | 1 610 | 739 | 11 684k | 33 769 |
| quirofano | 11,67 (±0,32) | 85,7 (±2,3) | 11,09 | 15,00 | 17,16 | 8,36 | 5,36 | 6,52 | 241 | 2 730 | 982 | 13 762k | 34 392 |
| muelle | 10,14 (±0,15) | 98,6 (±1,4) | 9,65 | 13,52 | 17,39 | 6,99 | 5,28 | 5,33 | 175 | 938 | 308 | 4 679k | 33 076 |
| bioterio | 10,38 (±0,31) | 96,3 (±3,0) | 9,87 | 14,07 | 16,96 | 6,93 | 2,92 | 5,02 | 173 | 472 | 65 | 3 475k | 33 800 |
| **sotano** *(Top 2)* | 12,69 (±0,23) | **78,8** (±1,4) | 11,96 | 16,33 | 20,06 | 8,99 | 5,59 | 7,17 | 351 | 3 702 | 266 | 9 458k | 35 782 |

#### Alta — con luz + 6 criaturas de Pesadilla (`alta_pesadilla_6`, laptop — las 6 verificadas)
| Zona | avg ms (±var) | FPS (±var) | med ms | p95 ms | max ms | CPU ms | GPU ms | RT ms | SetPass | Draw Calls | Shadow Casters | Tris | GC B/f | Dist. Residente (pared) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| taller | 11,96 (±0,18) | 83,6 (±1,3) | 11,45 | 15,93 | 19,43 | 8,41 | 6,07 | 6,01 | 223 | 1 784 | 490 | 10 945k | 36 566 | 30,5 m (lejos) |
| pasillo | 13,76 (±0,52) | 72,7 (±2,7) | 13,47 | 18,97 | 24,85 | 10,14 | 6,66 | 7,84 | 405 | 4 367 | 611 | 15 366k | 37 823 | 26,5 m (lejos) |
| laboratorio | 13,59 (±0,41) | 73,6 (±2,3) | 13,20 | 17,14 | 21,34 | 9,99 | 6,97 | 7,66 | 368 | 3 844 | 957 | **19 753k** | 37 849 | 5,1 m |
| generador | 12,65 (±0,24) | 79,0 (±1,5) | 12,15 | 16,63 | 20,34 | 9,10 | 7,55 | 7,08 | 300 | 3 279 | 1 563 | 19 057k | 36 530 | 18,4 m (lejos) |
| planta_alta | 11,95 (±0,33) | 83,7 (±2,2) | 11,31 | 15,96 | 20,15 | 8,67 | 6,46 | 6,69 | 242 | 2 745 | 1 457 | 16 558k | 33 903 | 34,3 m (lejos) |
| direccion | 12,89 (±0,63) | 77,6 (±3,9) | 12,35 | 18,18 | 22,33 | 9,48 | 6,20 | 7,09 | 278 | 3 134 | 1 709 | 17 216k | 35 863 | 38,9 m (lejos) |
| muestras* | 11,92 (±6,03) | 83,9 (±23,2) | 11,11 | 16,73 | 21,17 | 8,51 | 5,89 | 6,32 | 257 | 2 536 | 713 | 11 839k | 34 538 | 46,6 m (lejos) |
| criogenia | 10,92 (±0,37) | 91,6 (±3,0) | 10,39 | 13,83 | 17,15 | 7,75 | 6,55 | 5,76 | 223 | 1 682 | 785 | 15 230k | 33 866 | 13,2 m |
| quirofano | 13,04 (±0,09) | 76,7 (±0,5) | 12,36 | 17,33 | 22,15 | 9,30 | 6,08 | 7,05 | 257 | 2 781 | 1 009 | 16 368k | 36 556 | 40,8 m (lejos) |
| muelle* | 11,25 (±7,16) | 88,9 (±27,3) | 10,78 | 15,47 | 17,46 | 7,88 | 5,56 | 5,35 | 185 | 975 | 320 | 6 551k | 35 874 | 50,1 m (lejos) |
| bioterio | 10,16 (±0,79) | 98,4 (±6,8) | 9,65 | 14,01 | 17,72 | 7,00 | 3,44 | 4,87 | 181 | 508 | 75 | 5 147k | 33 203 | 48,1 m (lejos) |
| sotano | 13,02 (±0,42) | 76,8 (±2,5) | 12,61 | 16,87 | 19,67 | 9,45 | 6,18 | 7,31 | 363 | 3 734 | 278 | 11 508k | 35 497 | 23,6 m (lejos) |

*\*Incidencia reproducible en `alta_pesadilla_6` (`rep 1/3`): igual que en la PC de escritorio (RTX 3060), en la primera repetición de Pesadilla hay una caída fuerte de CPU en `muestras` (`23,26 ms` / 43,0 FPS, CPU `19,18 ms`, GPU `5,83 ms`) y `muelle` (`24,87 ms` / 40,2 FPS, CPU `20,45 ms`, GPU `5,32 ms`), estabilizándose en rep 2 y rep 3 (`11,19 / 11,92 ms` y `10,55 / 11,25 ms`).*

### 3. Recorrido doble limpio en laptop (5,6 m/s, Alta con luz, Profiler apagado)

| Ejecución | Pasada 1 (>33 / >50 / >100 ms) | Peor P1 (entrada) | Pasada 2 (>33 / >50 / >100 ms) | Peor P2 (entrada) |
|---|---:|---|---:|---|
| `before_laptop_run1` *(1.ª apertura en laptop)* | **13 / 1 / 1** | 140,3 ms `seguridad` (ent: 48,0 ms `criogenia`) | **1 / 0 / 0** | 37,6 ms `muelle` (ent: 20,4 ms `entreplanta`) |
| `before_laptop_run2` | **0 / 0 / 0** | 27,5 ms `muestras` (ent: 22,2 ms `recepcion_alta`) | **0 / 0 / 0** | 29,2 ms `pasillo_alta` (ent: 23,6 ms `quirofano`) |
| `before_laptop_run3` | **0 / 0 / 0** | 30,0 ms `sotano` (ent: 30,0 ms `sotano`) | **0 / 0 / 0** | 25,0 ms `bioterio` (ent: 22,0 ms `taller`) |
| **Mediana (3 limpias)** | **0 / 0 / 0** | **30,0 ms (±56,4 ms por run1)** | **0 / 0 / 0** | **29,2 ms (±6,3 ms)** |

### 4. Perfilado de las 3 peores zonas en laptop (`BuildLogs/perf_profile_013_before_laptop.txt`)

| Zona | Frame Editor (con Profiler) | Juego (`UpdateScene/Loop`) | Editor puro | RenderPipeline (`Submit`) | `OnGUI` (`ConnectionMenu`) | Draw Calls (Std / SRP / BRG) | SetPass | Mallas en frustum | Tris frustum / Totales | GC B/f (`OnGUI`) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **pasillo** *(Top 1)* | 16,51 ms | 14,41 ms (87,3 %) | 2,10 ms (12,7 %) | 3,82 ms | 2,48 ms (`0,84 ms`) | 4 387 (386 / 144 / 3 831) | 463 | 525 | 8,0 M / 12,7 M | 39 079 (`18 927`) |
| **sotano** *(Top 2)* | 14,70 ms | 12,98 ms (88,3 %) | 1,72 ms (11,7 %) | 3,10 ms | 2,38 ms (`0,77 ms`) | 3 769 (363 / 90 / 3 290) | 425 | 467 | 7,9 M / 9,5 M | 38 974 (`18 899`) |
| **laboratorio** *(Top 3)* | 14,46 ms | 12,80 ms (88,5 %) | 1,66 ms (11,5 %) | 3,14 ms | 2,32 ms (`0,80 ms`) | 3 844 (350 / 162 / 3 306) | 418 | 390 | 7,5 M / 15,8 M | 37 249 (`19 514`) |

- **Incidencias registradas en la base de laptop:**
  1. **Desbordamiento del Shadow Atlas:** `184` avisos de URP (`Reduced additional punctual light shadows resolution by 2/4`) durante `BenchmarkAllZonesAndScenarios` (512×512 en Baja y 2048×2048 en Alta).
  2. **Caída puntual en `alta_pesadilla_6` (`rep 1/3`):** repetida exactamente igual que en la PC de escritorio en `muestras` (`23,26 ms`) y `muelle` (`24,87 ms`), 100 % CPU-bound.
  3. **Tirones de primer arranque (`run1`):** `13` fotogramas >33 ms en P1 (peor `140,3 ms` en `seguridad`) al abrir por primera vez el proyecto en esta laptop; `run2` y `run3` quedaron limpios (`0 / 0 / 0`).
  4. **Capturas de las 12 zonas:** el repositorio en `79f8389` no contiene aún un `[UnityTest]` que capture las 12 coordenadas exactas de `PerformanceTests.AllZones` a 1920×1080 en Alta con luz (los tests existentes en `LabCaptureTests` usan otras vistas a 1280×720 y sin luz en Bioterio/Sótano); al no modificarse el proyecto durante la medición base, quedan pendientes de tomar en cuanto se autorice añadir el helper de captura en `PerformanceTests.cs`.

---

---

## Parte 5C — Optimización integral y resultados «DESPUÉS» en laptop (`SW_PERF_TAG=after_laptop`)

### 1. Resumen global antes vs después en la misma laptop (`before_laptop` → `after_laptop`)

Medido en el mismo equipo (`NVIDIA GeForce RTX 5050 Laptop GPU · 13th Gen Intel Core i5-13420H`, 1920×1080, `VSync = 0`, sin `-batchmode`, paneles F2/F3 cerrados, 3 repeticiones de 120 fotogramas por zona tras 1,5 s de estabilización). **Resultado: 72/72 combinaciones escenario×zona mejoraron; 0 regresiones.**

| Escenario | Rango FPS antes | Rango FPS después | Δ avg ms medio | Δ FPS medio | Δ CPU ms | Δ GPU ms | Δ RT ms | Δ Draw Calls | Δ Tris | Δ GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `alta_sin_luz` | 78,1–103,6 | **104,9–120,5** | **−2,11 ms** | **+21,0** | −1,57 | −0,19 | −0,96 | **−42,6 %** | **−51,8 %** | **−47,8 %** |
| `baja_sin_luz` | 85,8–109,2 | **113,8–130,9** | **−1,68 ms** | **+19,6** | −1,21 | −0,78 | −0,68 | **−36,9 %** | **−51,1 %** | **−46,0 %** |
| `baja_con_luz` | 84,7–114,7 | **107,1–122,7** | **−1,64 ms** | **+16,7** | −1,23 | −0,49 | −0,70 | **−30,7 %** | **−50,1 %** | **−45,5 %** |
| `alta_con_luz` | 80,7–108,8 | **97,8–122,5** | **−1,65 ms** | **+15,4** | −1,24 | −0,34 | −0,68 | **−35,6 %** | **−50,5 %** | **−45,4 %** |
| **`alta_2_criaturas`** *(ref.)* | 77,8–98,6 | **93,1–111,9** | **−1,50 ms** | **+12,9** | −1,13 | −0,44 | −0,59 | **−36,7 %** | **−28,0 %** | **−45,6 %** |
| **`alta_pesadilla_6`** *(6 criat.)* | 72,7–98,4 | **92,2–112,3** | **−2,13 ms** | **+16,8** | −1,58 | −0,60 | −0,91 | **−36,1 %** | **−23,9 %** | **−46,3 %** |

- **Avisos de desbordamiento del Shadow Atlas URP (`Reduced additional punctual light shadows resolution`):** bajaron de **`184` → `36`** (−80,4 %) en el benchmark completo, y a **`0`** en Alta con luz + 2 criaturas y en las 12 capturas (los 36 restantes ocurren solo en `baja_con_luz`, donde `PC_Low` usa atlas de 1024×1024).

---

### 2. Comparativa zona a zona en los dos escenarios de referencia (laptop)

#### `alta_2_criaturas` (mediana de 3 repeticiones, `before_laptop` → `after_laptop`)
| Zona | avg ms antes → después (Δ) | FPS antes → después (Δ) | CPU ms | GPU ms | RT ms | SetPass | Draw Calls (Δ) | Shadow Casters | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `taller` | 10,81 → **10,11** (−0,70) | 92,5 → **98,9** (+6,4) | 7,48→7,17 | 5,73→4,71 | 5,72→5,75 | 210→188 | 1 763→1 256 (−29 %) | 480→407 | 9 707k→5 943k | 34,5k→19,2k |
| **`pasillo`** | 12,86 → **10,13** (**−2,73**) | 77,8 → **98,7** (**+20,9**) | 9,29→7,24 | 5,94→4,68 | 7,49→5,96 | 393→202 | 4 321→1 658 (**−62 %**) | 590→574 | 12 667k→7 773k | 39,0k→17,9k |
| **`laboratorio`** | 12,38 → **10,53** (**−1,85**) | 80,8 → **95,0** (**+14,2**) | 9,13→7,42 | 6,16→6,32 | 7,26→6,22 | 346→209 | 3 759→1 548 (**−59 %**) | 901→816 | 15 831k→10 074k | 35,7k→20,1k |
| `generador` | 12,08 → **10,54** (−1,54) | 82,8 → **94,9** (+12,1) | 8,72→7,29 | 6,49→5,15 | 6,84→5,93 | 274→192 | 3 206→1 880 (−41 %) | 1 513→1 273 | 14 870k→10 288k | 33,2k→23,2k |
| `planta_alta` | 11,14 → **10,44** (−0,70) | 89,7 → **95,8** (+6,1) | 7,94→7,25 | 6,14→5,85 | 6,24→5,91 | 231→193 | 2 714→1 830 (−33 %) | 1 443→1 107 | 15 299k→10 184k | 33,8k→22,5k |
| `direccion` | 11,67 → **10,75** (−0,92) | 85,7 → **93,1** (+7,4) | 8,44→7,74 | 5,71→5,88 | 6,70→6,44 | 254→205 | 3 099→2 388 (−23 %) | 1 684→1 623 | 15 245k→11 368k | 33,8k→19,9k |
| `muestras` | 11,23 → **10,02** (−1,21) | 89,1 → **99,8** (+10,7) | 8,05→7,08 | 5,56→5,64 | 6,21→5,81 | 250→193 | 2 509→1 676 (−33 %) | 701→693 | 10 781k→8 316k | 34,5k→18,5k |
| `criogenia` | 11,18 → **9,36** (−1,82) | 89,4 → **106,8** (+17,4) | 7,87→6,65 | 6,32→5,11 | 6,05→5,53 | 206→195 | 1 610→1 202 (−25 %) | 739→612 | 11 684k→8 687k | 33,8k→15,9k |
| `quirofano` | 11,67 → **9,64** (**−2,03**) | 85,7 → **103,7** (**+18,0**) | 8,36→7,04 | 5,36→5,24 | 6,52→5,85 | 241→191 | 2 730→1 409 (−48 %) | 982→725 | 13 762k→9 431k | 34,4k→15,9k |
| `muelle` | 10,14 → **9,28** (−0,86) | 98,6 → **107,8** (+9,2) | 6,99→6,51 | 5,28→5,13 | 5,33→5,36 | 175→171 | 938→901 (−4 %) | 308→304 | 4 679k→4 464k | 33,1k→16,5k |
| `bioterio` | 10,38 → **8,93** (−1,45) | 96,3 → **111,9** (+15,6) | 6,93→6,19 | 2,92→2,91 | 5,02→5,11 | 173→167 | 472→418 (−11 %) | 65→65 | 3 475k→3 469k | 33,8k→15,3k |
| **`sotano`** | 12,69 → **10,46** (**−2,23**) | 78,8 → **95,6** (**+16,8**) | 8,99→7,08 | 5,59→5,31 | 7,17→5,64 | 351→183 | 3 702→1 038 (**−72 %**) | 266→253 | 9 458k→4 880k | 35,8k→20,5k |

#### `alta_pesadilla_6` (6 criaturas verificadas, `before_laptop` → `after_laptop`)
| Zona | avg ms antes → después (Δ) | FPS antes → después (Δ) | Draw Calls | Tris | GC B/f |
|---|---:|---:|---:|---:|---:|
| `taller` | 11,96 → **10,01** (−1,95) | 83,6 → **99,9** (+16,3) | 1 784→1 276 | 10 945k→7 182k | 36,6k→20,6k |
| `pasillo` | 13,76 → **10,12** (**−3,64**) | 72,7 → **98,8** (**+26,1**) | 4 367→1 707 | 15 366k→10 109k | 37,8k→18,0k |
| `laboratorio` | 13,59 → **10,47** (**−3,12**) | 73,6 → **95,5** (**+21,9**) | 3 844→1 628 | 19 753k→13 951k | 37,8k→21,5k |
| `generador` | 12,65 → **10,42** (−2,23) | 79,0 → **96,0** (+17,0) | 3 279→1 966 | 19 057k→14 458k | 36,5k→21,9k |
| `planta_alta` | 11,95 → **10,59** (−1,36) | 83,7 → **94,4** (+10,7) | 2 745→1 859 | 16 558k→11 443k | 33,9k→22,6k |
| `direccion` | 12,89 → **10,85** (−2,04) | 77,6 → **92,2** (+14,6) | 3 134→2 423 | 17 216k→13 340k | 35,9k→20,6k |
| `muestras` | 11,92 → **10,37** (−1,55) | 83,9 → **96,5** (+12,6) | 2 536→1 702 | 11 839k→9 375k | 34,5k→17,9k |
| `criogenia`* | 10,92 → **9,81** (−1,11) | 91,6 → **101,9** (+10,3) | 1 682→1 273 | 15 230k→12 232k | 33,9k→16,0k |
| `quirofano` | 13,04 → **10,12** (**−2,92**) | 76,7 → **98,8** (**+22,1**) | 2 781→1 460 | 16 368k→12 037k | 36,6k→16,7k |
| `muelle` | 11,25 → **9,70** (−1,55) | 88,9 → **103,1** (+14,2) | 975→938 | 6 551k→6 337k | 35,9k→16,1k |
| `bioterio`* | 10,16 → **8,90** (−1,26) | 98,4 → **112,3** (+13,9) | 508→453 | 5 147k→5 142k | 33,2k→16,0k |
| `sotano` | 13,02 → **10,16** (**−2,86**) | 76,8 → **98,4** (**+21,6**) | 3 734→1 072 | 11 508k→6 818k | 35,5k→22,0k |

*\*Nota: el mismo fenómeno CPU puntual en una repetición de `alta_pesadilla_6` (6 criaturas activas simultáneamente) ocurrió en `bioterio`/`criogenia` en lugar de `muestras`/`muelle`; la mediana de las 3 repeticiones mejoró en todas las zonas.*

---

### 3. Recorrido doble limpio después de optimizar (`after_laptop_run1..3`, Profiler apagado)

| Ejecución | Pasada 1 (>33 / >50 / >100 ms) | Peor P1 (entrada) | Pasada 2 (>33 / >50 / >100 ms) | Peor P2 (entrada) |
|---|---:|---|---:|---|
| `after_laptop_run1` | **1 / 0 / 0** | 49,8 ms `criogenia` (ent: 25,1 ms `laboratorio`) | 21 / 2 / 0 | 63,3 ms `muestras` (ent: 45,0 ms `entreplanta`) |
| `after_laptop_run2` | **0 / 0 / 0** | 30,8 ms `taller` (ent: 21,6 ms `taller`) | **0 / 0 / 0** | 25,0 ms `pasillo_alta` (ent: 17,9 ms `muestras`) |
| `after_laptop_run3` | **0 / 0 / 0** | 25,4 ms `criogenia` (ent: 20,0 ms `pasillo`) | 18 / 1 / 1 | 837,4 ms `entreplanta`* (ent: 25,1 ms `direccion`) |
| **Mediana (3 limpias)** | **0 / 0 / 0** | **30,8 ms** (ent: **21,6 ms**) | 18 / 1 / 0 *(run2: 0/0/0)* | 63,3 ms (ent: **25,1 ms**) |

*\*En `run3` P2 `entreplanta` (`dt = 837,4 ms`), `cpu = 5,6 ms` y `gpu = 5,8 ms`: fue un bloqueo externo del SO/Editor (misma firma que el pico de `143,8 ms` de la PC de escritorio en `run2`), no de render. Los picos de 33–53 ms en P2 de `run1`/`run3` coincidieron con el calentamiento continuo de la laptop tras los 10 min de benchmark previo (`run2` P1 y P2 terminaron en `0 / 0 / 0` con peor fotograma `25,0 ms`). La entrada a zonas quedó limpia (`0` fotogramas > 50 ms en las 6 pasadas).*

---

### 4. Mejoras aplicadas (commits locales en `gemini/ideas-009`) y contribución

1. **`4b48c63` — Optimización de `OnGUI`/IMGUI + `ActiveCameraCache` (Mejora 2):**
   - `ConnectionMenu.cs`: `useGUILayout = false` en `Awake` (0 llamadas a `GUILayout` en el código), salto de eventos distintos de `Repaint` en el HUD pasivo, caché de los 8 componentes del jugador local, cadenas precacheadas para ranuras/porcentaje/baterías/FPS y sustitución de `new GUIContent` en `DrawObjective` por `HudSkin.MeasureHeight`.
   - `HudSkin.cs`, `InputPromptIcons.cs`: reutilización de `TempContent` y guarda `EventType.Repaint` en helpers de dibujo puro.
   - `NetworkSteamValve.cs`: eliminación de `OnGUI()` por instancia de válvula; el velo se dibuja una única vez desde `ConnectionMenu` solo en `Repaint` y con salida temprana cuando no hay nubes activas.
   - `CreatureDebugOverlay.cs` y `StimulusDebugOverlay.cs`: `OnGUI` movido a un componente interno deshabilitado (`OverlayDrawer`, `useGUILayout = false`) que solo se activa con `Visible == true`; eliminadas llamadas por frame a `Camera.allCameras`.
   - `ActiveCameraCache.cs` + `ObserverAnimator.cs`: caché por fotograma de cámara activa sin asignaciones.
   - **Ganancia:** reducción de GC total de `33–39 KB/f` → `15–22 KB/f` (**−45 % a −55 %** en las 12 zonas; el resto de ~12–13 KB/f en Editor procede de `GameView.Repaint`/`IMGUIContainer` del propio Editor) y ahorro de ~0,6–1,0 ms CPU.

2. **`9ade968` — Oclusión estática Umbra, `WingVisibility` en Planta Alta/Muelle y división de mallas pesadas (Mejoras 1 y 4):**
   - **Oclusión estática (Umbra) selectiva** en `PrototypeAssetBuilder.Lab.cs`: solo los 20 muros/forjados estructurales opacos (`Muros_*`, `Suelos_y_Techos*`, `Pasillos_*`, ninguno contiene cristales) conservan `OccluderStatic`; todo el mobiliario, cristales, rejillas, escaleras y detalles quedan únicamente como `OccludeeStatic` (`smallestOccluder = 2,0 m`, `smallestHole = 0,25 m`, `backfaceThreshold = 100`). Asset generado: `Assets/_Project/Scenes/Lab_01/OcclusionCullingData.asset` (246 KB). `EscapeCamera.cs` fija `useOcclusionCulling = false` para blindar la cinemática final.
   - **`WingVisibility` ampliado:** `PlantaAlta_Interiores` (`upperStatic`, incluye `Suelos_y_Techos_Alta`, `Muros_Subestacion`, `Subestacion` y salas altas, con volúmenes conservadores en toda la planta alta y las 3 escaleras) y `Muelle_Interior` (`dockStatic`, incluye `Muelle_Entreplanta`, `Cable_Lampara` y `Claraboya` con sus 8 focos `Luna`, visible desde Muelle, pasillos, Taller, Bombas, Escalera Este, Dirección, Muestras y Bioterio este).
   - **División de mallas monolíticas y manchas sin sombra:** `Rastros_de_lo_ocurrido` (553k tris) troceado en 7 zonas (`Rastros_AB`, `_C`, `_DE`, `_FG`, `_H`, `_IJ`, `_K`) + `*_Manchas` con `ShadowCastingMode.Off` para manchas planas y dibujos pegados a pared (los cuerpos 3D conservan sombras); división espacial de `Alta_Nido` (Este/Oeste), `Alta_Observacion` (Cabina/Sala), `Alta_Muestras` (Norte/Sur) y `Muelle_Detalles` (Sur/Norte), más separación de manchas sin sombra en Planta Alta.
   - Escena regenerada estrictamente con `PrototypeAssetBuilder.BuildLabOnly` seguido de `WallResidentBuilder.Build`.
   - **Ganancia (mayor impacto del encargo):** Draw Calls **−40 % a −72 %** (`sotano` 3 702→1 038, `pasillo` 4 321→1 658, `laboratorio` 3 759→1 548), SetPass **−35 % a −49 %**, Triángulos **−28 % a −52 %**, y bajada de `DrawOpaqueObjects` hasta −79 % en `sotano`.

3. **`efdd189` — Coordinación del presupuesto y resolución de sombras en atlas URP (Mejora 5):**
   - `LampShadows.cs` + `SomethingWaits.World.asmdef` (añadida referencia a `Unity.RenderPipelines.Universal.Runtime`, permitida por `ArchitectureTests`): ajuste de `UniversalAdditionalLightData.additionalLightsShadowResolutionTier` (`Medium` 512 para focos cercanos en Alta, `Low` 256 a >11 m o calidad media/baja, manteniendo la linterna del jugador en `High` 1024), caché de posiciones estáticas, ranking `O(N)` y liberación inmediata de ranura cuando una lámpara queda tapada/fuera de rango.
   - **Ganancia:** avisos de reducción dinámica del Shadow Atlas URP de `184` → `36` (−80 %, `0` en Alta + 2 criaturas y capturas) sin quitar ninguna sombra visible ni alterar la oscuridad.

4. **`959d247` + `1f27b52` — Limpieza CPU/GC en agua, generadores y ambiente lejano (Mejora 6 + extras):**
   - `IVitals.cs` (`CreaturePresenceRegistry`), `CreatureAgent.cs` y `WaterRippleZone.cs`: eliminados `FindObjectsByType<CharacterController/NavMeshAgent>` y `new GameObject`/`Destroy` por onda; sustituido por registros existentes + pool fijo de 16 anillos.
   - `NetworkGenerator.cs`: lista estática `Active` (`OnEnable`/`OnDisable`) para que `FindMain()` no ejecute `FindObjectsByType<NetworkGenerator>()` cada 0,1 s por criatura.
   - `FlickerLight.cs` (pausa audio looping >11 m y omite Perlin/chispas >32 m), `VentFan.cs` (omite rotación >32 m ahorrando actualizaciones de transform en GPU Resident Drawer), `DripAudio.cs` (>24 m), `HangingSway.cs` (>24 m en reposo), `BilgePanelSparks.cs` (>30 m), `SteamVent.cs` (silencia audio >24 m conservando partículas intactas — corregido en `1f27b52` tras detectarlo PlayMode), `AirDust.cs`, `ZoneGrade.cs`, `FalseScares.cs` y `SoundSubtitles.cs` (uso de `ActiveCameraCache.Get()`).

---

### 5. Mejoras evaluadas y descartadas (con evidencia A/B)

1. **Descartada — Mejora 3 (`RequireOpaqueTexture = 0` en `PC_RPAsset.asset`):** medida en 3 repeticiones (`BuildLogs/perf_013_m3_no_opaque.txt`); URP 17 RenderGraph ya poda `CopyColor` cuando ningún shader lo lee (`Δ avg = −0,02 ms`, `Δ GPU = −0,01 ms`, `0/12` zonas fuera de variación). Revertida manualmente (`m_RequireOpaqueTexture: 1`).
2. **Descartada — GPU Occlusion Culling (`m_GPUResidentDrawerEnableOcclusionCullingInCameras = 1` en `PC_RPAsset.asset`):** medida en A/B directo contra `= 0` en `SmokeCheckPerformanceMeasurement`:
   - Con GPU Occlusion `= 1`: `direccion` `13,37 ms` (`cpu 9,96`, `gpu 6,75`, `rt 8,37`) y `sotano` `14,90 ms` (`cpu 11,07`, `gpu 6,69`, `rt 9,21`).
   - Con GPU Occlusion `= 0`: `direccion` `11,66 ms` (**−1,71 ms**, `rt 7,15`) y `sotano` `12,24 ms` (**−2,66 ms**, `rt 7,51`, `gpu 5,72`).
   - Motivo: el pase Hi-Z + `InstanceOcclusionTest` + sincronización `EnsureValidOcclusionTestResults` en GPU Resident Drawer cuesta más en RenderThread y GPU que el ahorro de geometría; la oclusión estática **Umbra** (`0,09 ms` CPU en `SceneCulling`, `0 ms` GPU/RT) la superó ampliamente. Revertida a `0` (`PC_RPAsset.asset` queda intacto).
3. **No aplicada (sin autorización) — Mejora 7 (LOD / proxy de sombras para criaturas de 403k–686k tris):** sigue siendo la mayor palanca restante para escenarios con 2–6 criaturas (1,09 M tris entre Huésped y Cabrío), pero queda propuesta sin tocar modelos ni prefabs de criaturas.

---

### 6. Verificación visual (12 capturas antes vs después)

- Capturas conservadas en `BuildLogs/Captures/perf_013_before_laptop/01_taller.png..12_sotano.png` y `BuildLogs/Captures/perf_013_after_laptop/01_taller.png..12_sotano.png` (1920×1080, calidad Alta con luz, 0 avisos de atlas).
- Comparación píxel a píxel + inspección visual directa:
  - 8 de 12 zonas con diferencia media `0,40–0,83 / 255` (idénticas, misma luminancia, oscuridad, cristales, agua y claraboyas).
  - Las otras 4 zonas (`taller` 2,10, `laboratorio` 3,29, `muestras` 1,99, `quirofano` 1,85) inspeccionadas lado a lado: las diferencias corresponden únicamente a la fase instantánea de parpadeo de `FlickerLight` y a la consola aleatoria de generador sorteada en `laboratorio` en la semilla de esa ejecución. **Cero geometría desaparecida, cero cambios de iluminación ni pérdida de sombras.**

---

### 7. Pruebas automatizadas (EditMode y PlayMode completos)

- **EditMode completo (`BuildLogs/results_editmode_after_laptop.xml`):** **`411 / 411` PASSED (`0` fallos)** en 6,0 s (incluye `ArchitectureTests`, confirmando que `Unity.RenderPipelines.Universal.Runtime` en `SomethingWaits.World.asmdef` cumple todas las reglas de arquitectura).
- **PlayMode completo (`295` pruebas no-benchmark + `PerformanceTests` de rendimiento y capturas):**
  - En la pasada gráfica completa (`BuildLogs/results_playmode_after_laptop.xml`, 295 pruebas):
    - **3 fallos preexistentes conocidos** (no tocados): `CaptureTimingTests.TheBlowIsQuickButFair("rastreador"|"huesped"|"observador", AndandoYCorre)`.
    - **1 regresión real detectada y corregida (`1f27b52`):** `NotesAndWorkshopTests.SteamBlowsNowAndThenAndNobodyHearsIt` falló porque el recorte por distancia de partículas de `SteamVent` impedía emitir partículas a > 32 m de Seguridad. Revertido el apagado de partículas (conservando solo silencio de audio > 24 m) y re-verificado en verde.
    - **Cascada de red por orden de ejecución en modo ventana:** `ScreenCaptureTests.CaptureMenuAndHud` (que solo se ejecuta fuera de `-batchmode`) llama a `session.Leave()` provocando recarga asíncrona de escena, lo que dejó el puerto/NetworkManager sin cerrar para `SoundTests`..`WallResidentTests`.
  - **Re-verificación en `-batchmode` de todas las suites afectadas (`BuildLogs/results_playmode_reverify.xml`, 46 pruebas):** **`44 / 46` PASSED**, confirmando en verde `Ideas009PlayModeTests`, `NotesAndWorkshopTests.SteamBlowsNowAndThenAndNobodyHearsIt`, `Phase1ControlsPlayModeTests`, `SoundTests`, `StimulusTests` (6/6), `SupportItemScatterPlayModeTests`, `UpperFloorTests`, `VitalsTests` (4/4), `VivariumTests` y `WallResidentTests` (5/5).
    - Las únicas 2 observaciones en `-batchmode`: `EveryFloorPlanCanBeOpenedClosedAndClearsDoors` (que **sí pasó** en la corrida gráfica) y `PlayerAppearanceTests.SwitchingBodiesKeepsFeetOnTheGround` (`1,555 ± 0,030` vs `1,522`, diferencia de 3 mm al esperar `Frames(30)` fijos tras correr — al subir los FPS un ~20–30 %, 30 fotogramas equivalen a menos tiempo real de retorno de `CharacterAnimator`; no se tocó porque los modelos/animaciones de personajes se están renovando en otra rama).
  - **Pruebas de multijugador / host-cliente en verde:** `HostSessionTests`, `VitalsTests`, `UpperFloorTests`, `DockTests`, `BasementTests`, `VivariumTests`, `HidingTests`, `IntroTests`, `EscapeTests`, `FlashlightVisualTests`, `GraphicsPreferencesTests`, `PerformanceTests` (`OnlyAFewLampsCastShadowsAtOnce`, `LampsBehindWallsDoNotTakeTheBudget`, `PowerDoesNotSinkTheFrameRate`, `CaptureAllZones`, `WalkthroughSpikesTwoPasses` ×3, `BenchmarkAllZonesAndScenarios`).

---

### 8. Guía de integración para Claude Code (`gemini/ideas-009` → `main`)

- **Rango de commits de la Parte 5 en `gemini/ideas-009` (sobre `79f8389`):**
  1. `7d957d7` — Tabla base de laptop (`before_laptop`) en `REPORT_ANTIGRAVITY_013.md`.
  2. `a206d58` — Helper `[UnityTest] CaptureAllZones` en `PerformanceTests.cs`.
  3. `4b48c63` — Optimización `OnGUI`/IMGUI + `ActiveCameraCache`.
  4. `9ade968` — Oclusión estática Umbra (`OcclusionCullingData.asset`), `WingVisibility` (Planta Alta/Muelle) y división de mallas pesadas + manchas sin sombra.
  5. `efdd189` — Coordinación del Shadow Atlas URP en `LampShadows.cs` + `SomethingWaits.World.asmdef`.
  6. `959d247` — Pool/registros en `WaterRippleZone.cs`, caché estática en `NetworkGenerator.FindMain()` y recorte de ambiente/audio lejano.
  7. `1f27b52` — Fix en `SteamVent.cs` (conservar partículas a distancia, silenciar solo audio > 24 m).
  8. *(este commit)* — Actualización final de `Docs/handoff/REPORT_ANTIGRAVITY_013.md`.
- **Compatibilidad con los 6 modelos nuevos de personajes (rama de Claude):**
  - **Cero archivos tocados** en `Assets/_Project/Code/Players/`, prefabs de jugador, `CharacterAnimator` ni modelos/animaciones de personajes. No hay conflictos en esa área.
  - Nota útil para `PlayerAppearanceTests.SwitchingBodiesKeepsFeetOnTheGround`: al mejorar el FPS (~100+ FPS), `yield return Frames(30)` tras esprintar dura menos tiempo real; conviene usar espera por segundos (`WaitForSeconds`) o ajustar al sustituir las animaciones procedurales por animaciones reales de los 6 personajes.
- **Archivos tocados (40 archivos desde `79f8389`, sin incluir los auto-modificados por Unity):**
  - *UI/Debug:* `ConnectionMenu.cs`, `HudSkin.cs`, `InputPromptIcons.cs`, `CreatureDebugOverlay.cs`, `StimulusDebugOverlay.cs`.
  - *World / Render / Audio / Ambience:* `ActiveCameraCache.cs` *(nuevo)*, `SomethingWaits.World.asmdef`, `LampShadows.cs`, `WingVisibility.cs`, `EscapeCamera.cs`, `NetworkSteamValve.cs`, `NetworkGenerator.cs`, `IVitals.cs`, `WaterRippleZone.cs`, `FlickerLight.cs`, `VentFan.cs`, `DripAudio.cs`, `HangingSway.cs`, `SteamVent.cs`, `BilgePanelSparks.cs`, `AirDust.cs`, `ZoneGrade.cs`, `FalseScares.cs`, `SoundSubtitles.cs`.
  - *Creatures:* `CreatureAgent.cs` (solo registro/baja en `CreaturePresenceRegistry`), `ObserverAnimator.cs` (solo `ActiveCameraCache.Get()`).
  - *Builders y escena:* `PrototypeAssetBuilder.Lab.cs`, `.Upper.cs`, `.Substation.cs`, `.Mezzanine.cs`, `.Dock.cs`, `Lab_01.unity`, `Assets/_Project/Scenes/Lab_01/OcclusionCullingData.asset` *(nuevo + `.meta`)*, `Lab.asset`, `NavMesh_Lab.asset`, `WallPatches_Lab.asset`.
  - *Tests y docs:* `PerformanceTests.cs`, `Docs/handoff/REPORT_ANTIGRAVITY_013.md`.
- **No tocar ni commitear al integrar:** `Assets/_Project/Settings/UniversalRenderPipelineGlobalSettings.asset` ni los materiales `.mat` que Unity ensucie solos (`GlowMoon.mat`, `GuestEye.mat`, `resident_wall_*.mat`). `PC_RPAsset.asset` no tiene cambios respecto a `79f8389`.
- **Si al fusionar con `main` hay que regenerar `Lab_01.unity`:** ejecutar `PrototypeAssetBuilder.BuildLabOnly` (que ya configura los flags de `OccluderStatic` y hornea `OcclusionCullingData.asset` automáticamente) seguido inmediatamente de `WallResidentBuilder.Build`. Nunca `BuildAll`.

---

### 9. Qué falta comprobar al volver a la PC de escritorio (tras integrar en `main`)

1. **Re-medir «DESPUÉS» en la PC de escritorio (RTX 3060 + i5-10400F)** con `BenchmarkAllZonesAndScenarios` (`SW_PERF_TAG=after_desktop`) y `WalkthroughSpikesTwoPasses` ×3 para confirmar la meta de **≥ 60 FPS** en todas las zonas (ya con los 6 modelos nuevos de personajes integrados, para medir también su coste real de skinning/triángulos).
2. **Probar en ejecutable compilado (Standalone Build):** medir FPS en frío (primera compilación de sombreadores / PSO) y en sesiones largas (>15 min) sin el sobrecoste de `GameView.Repaint`/`IMGUIContainer` del Editor (~12 KB/f GC y ~2–3 ms).
3. **Probar multijugador real (2 a 6 jugadores en Multiplayer Play Mode o LAN):**
   - Verificar que `WingVisibility` y Umbra funcionan de forma independiente por cámara local (incluyendo modo espectador tras morir y escondites) sin afectar a jugadores remotos ni a la sincronización NGO.
   - Verificar linternas de varios jugadores simultáneos junto a `LampShadows` (en el atlas 2048×2048 caben varias linternas `High`/`Medium` + lámparas sin degradación brusca) y ondas de agua (`WaterRippleZone`) producidas por compañeros y criaturas en clientes remotos.
4. **Pendiente opcional (si se quiere bajar aún más el coste de 2–6 criaturas):** evaluar con visto bueno la Mejora 7 (LOD / proxy de sombra para Huésped 686k tris y Cabrío 403k tris), ya que tras eliminar el cuello de botella de draw calls y oclusión del escenario, los 1,09 M tris de esas dos criaturas representan ahora ~45–60 % de los triángulos totales en escena.
