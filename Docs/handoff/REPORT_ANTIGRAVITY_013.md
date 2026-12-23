# Informe — Encargo 013 (Antigravity)

- **Proyecto:** SOMETHING WAITS (Unity 6000.6.2f1, URP 17, C#, NGO, host autoritativo)
- **Rama:** `gemini/ideas-009`
- **Estado:** Partes 1–4 completadas y revisadas (`6df952a`). Parte 5: medición del **«ANTES»** completada (`9d2be2a`), **pendiente de visto bueno para aplicar mejoras**.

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

*(Las tablas de «DESPUÉS», ganancia por cambio, resultados finales de EditMode/PlayMode completos y lista de pruebas pendientes en build compilada / equipo modesto / multijugador se completarán al aplicar las mejoras tras el visto bueno).*
