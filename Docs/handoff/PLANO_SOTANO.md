# Plano del Sótano Inundado — Planta −1 (Parte 4A)

> **Estado:** Plano técnico para construir en Parte 4B (`PrototypeAssetBuilder.Basement.cs`).  
> **Decisiones aplicables:** D-19 (todo abierto siempre, incluso en solitario), D-20 (contenedores/objetos sin cambiar obligatorios), D-21 (escondites con tirada), C-05 (ruido de agua percibido por criaturas).

---

## 1. Emplazamiento, medidas y alturas

- **Huella:** `x = -20.0 … 30.0` (50 m) × `z = -24.0 … 12.0` (36 m) = **1.800 m²** bajo el laboratorio actual.
- **Cotas verticales:**
  - Suelo del sótano: **`y = -4.0 m`** (Cuadros eléctricos elevado y seco a `y = -3.70 m` con rampas suaves de 0,30 m).
  - Nivel de agua inundada: **`y = -3.85 m`** (0,15 m sobre el suelo = hasta los tobillos). Baja a `y = -4.04 m` (seco) al completar el achique.
  - Techo del sótano: **`y = -0.80 m`** (altura libre `3.2 m` bajo losa; tuberías de techo a `y = -1.25 m`, dejando `2.75 m` libres para caminar de pie).
  - Desvío corto agachado (opcional): conducto de `1.25 m` de alto entre Archivo hundido y Cisterna.
- **Compatibilidad con El Trepador:** `ClimberBody` navega sobre el NavMesh del suelo y eleva su modelo hijo `Lift` hasta el techo mediante raycast. Con el techo sólido y las tuberías a `y = -1.25 … -0.80`, El Trepador aprovecha las tuberías y el techo del sótano **sin reescribir el sistema de escalada**.

---

## 2. Las dos entradas (siempre abiertas, sin escalera de mano)

Comprobación de `Stairs()` (5,7 × 9,7 m): **no cabe en la Sala de bombas** sin chocar con las bombas en `(21.4, -11.2)`, `(25.6, -11.2)` y `(22.4, -5.6)` ni con el depósito en `(28.5, -3.0)`. Se crea una escalera recta compacta `BasementStair()` (`2.0–2.2 m × 6.4 m`, pendiente ~32° < `agentSlope 40°`, rampa de colisión continua + peldaños + barandillas) transitable por jugadores y criaturas.

| Entrada | Ubicación en planta baja | Hueco real en losa `y = 0` | Llegada en sótano (`y = -4`) | Acceso |
|---|---|---|---|---|
| **Entrada 1 (Escalera desde Bombas)** | Sala de bombas (`x 16…30, z -14…-1`), borde oeste despejado (los dos bidones de `17.0, -1.9` se corren a `19.4, -1.8`). | `x = 16.4 … 18.6`, `z = -7.8 … -1.4` (2,2 × 6,4 m). | **Sala de achique** (baja de sur `z = -7.8` a norte `z = -1.4`). | Siempre abierta (sin cerradura). |
| **Entrada 2 (Escotilla desde Dormitorios)** | Dormitorios (`x -20…-6, z -15…-6`), zona libre entre la mesa (`x -13.4`) y los depósitos (`x -6.75`). | `x = -10.8 … -8.8`, `z = -13.8 … -7.4` (2,0 × 6,4 m), con marco de escotilla abierta en la boca superior. | **Taller de mantenimiento** (baja de norte `z = -7.4` a sur `z = -13.8`). | Siempre abierta (sin cerradura). |

Ambas losas (`Sala de bombas` y `Dormitorios`) se dividen en piezas reales alrededor de los huecos (no se esconden: hay abertura física real y NavMesh continuo).

---

## 3. Distribución de salas (6 salas, todas con ≥ 2 salidas)

| # | Sala | Coordenadas (x, z) | Área | Agua | Salidas | Contenido |
|---|---|---|---|---|---|---|
| 1 | **Taller de mantenimiento** | `x -20 … -4`, `z -24 … -6` | 288 m² | **Seca** | 3: Escalera a Dormitorios, Norte (`x -12, z -6` Archivo), Este (`x -4, z -15` Cisterna) | Bancos, estanterías, escondite (`Taquilla_Sotano_Taller`), plano del sótano, contenedores (caja con **Palanca**, armario libre). |
| 2 | **Archivo hundido** | `x -20 … -4`, `z -6 … 12` | 288 m² | **Inundada** | 3: Sur (`x -12, z -6` Taller), Este (`x -4, z 3` Galería), conducto agachado corto a Cisterna (`x -4, z -4`) | Estanterías caídas, cajas flotando, 2 notas legibles (`Nota_Sotano_1`, `Nota_Sotano_2`) y contenedor con **Tarjeta verde**. |
| 3 | **Cisterna** | `x -4 … 14`, `z -24 … -6` | 324 m² | **Inundada** (con borde seco perimetral más largo) | 3: Oeste (`x -4, z -15` Taller), Norte (`x 5, z -6` Galería), Este (`x 14, z -15` Cuadros) | Sala amplia con 6 columnas de hormigón, reflejos, luces de emergencia rojas, pasarelas secas laterales para elegir ruta lenta y silenciosa. |
| 4 | **Galería de tuberías** | `x -4 … 14`, `z -6 … 12` | 324 m² | **Inundada** | 3: Oeste (`x -4, z 3` Archivo), Sur (`x 5, z -6` Cisterna), Este (`x 14, z 3` Achique) | Filas de tuberías gruesas con fugas de vapor y goteo ambiental, escondite (`Contenedor_Sotano_Tuberias`). |
| 5 | **Cuadros eléctricos** | `x 14 … 30`, `z -24 … -10` | 224 m² | **Seca y elevada** (`y = -3.70`) | 2: Oeste (`x 14, z -15` Cisterna), Norte (`x 22, z -10` Achique) | Paneles eléctricos con chispas, escondite (`Taquilla_Sotano_Cuadros`), cuadro con **Tarjeta amarilla** y jaula con **Pinzas**. |
| 6 | **Sala de achique** | `x 14 … 30`, `z -10 … 12` | 352 m² | **Inundada** (plataforma seca en el panel) | 3: Escalera a Bombas, Oeste (`x 14, z 3` Galería), Sur (`x 22, z -10` Cuadros) | Tres bombas industriales enormes y el **Panel de achique** (`BilgePumpPanel`) en `(25.0, -3.70, 5.0)`. |

**Superficie total:** 1.800 m².

---

## 4. Recorridos en bucle

- **Bucle principal del sótano:** Taller → Archivo hundido → Galería de tuberías → Sala de achique → Cuadros eléctricos → Cisterna → Taller.
- **Bucle vertical con planta baja:** Bombas → Escalera 1 → Sala de achique → Galería / Cisterna → Taller → Escotilla 2 → Dormitorios → Laboratorio → Bombas.
- **Elección táctico-sonora:** cruzar la Cisterna y la Galería en línea recta por el agua (rápido y ruidoso) o rodear por las pasarelas secas y salas secas (lento y silencioso).

---

## 5. Agua, ruido, bombas de achique y compatibilidad de planta −1

- **Agua y ruido (`FloodedWaterZone` + `BasementWaterSettings` + `PlayerNoiseEmitter`):**
  - El agua no mata, no ahoga y no frena al jugador.
  - `PlayerNoiseEmitter` (que ya usa `FootstepClassifier`) consulta `FloodedWaterZone.IsFloodedAt(transform.position)`: si hay agua, multiplica el estímulo de pasos según el ScriptableObject `BasementWaterSettings` (caminar más ruidoso, correr mucho más ruidoso, agachado muy bajo). Cuando se vacía el agua, deja de amplificar el ruido.
  - `WaterRippleZone` (local): genera ondas visibles y chapoteos audibles cuando pasa un jugador (`CharacterController`) o una criatura real (`NavMeshAgent`) por el agua — permite oír venir a las criaturas y ver ondas en el agua, nunca falsas.
- **Panel de achique (`BilgePumpPanel`, host autoritativo):**
  - `NetworkVariable<float> waterLevel01` (de `1f` a `0f` en ~40 s, configurable en `BasementWaterSettings`), sincronizado entre host y clientes.
  - Al activarse, emite `StimulusType.Machinery` periódicamente mientras las bombas rugen y el plano de agua desciende suavemente.
  - **100 % opcional:** nunca bloquea la misión ni impide completar el laboratorio.
- **Planta −1 en reparto, misión, bot y tests:**
  - `PrototypeAssetBuilder.Creature.cs`: ampliar NavMesh hacia abajo (`y` de `-5` a `9`) conservando el Bioterio.
  - `PrototypeAssetBuilder.Scatter.cs`: `FloorIndex = floor > 1f ? 1 : floor < -1f ? -1 : 0`; añadir zona `Sotano` con acceso libre (`RequiredAccess = None`).
  - `LabMission.cs` / textos de planta: distinguir planta `-1` («Sótano») de planta `0` («Planta baja») y `1` («Planta alta»).
  - `AutoplayBot.cs` y tests existentes: adaptar comprobaciones de altura donde asumían solo `y = 0` o `4`.
  - Rendimiento: `WingVisibility` en la raíz visual del Sótano + pocas luces rojas/emergencias gestionadas por `LampShadows`.

---

## 6. Lista de archivos que se crearán o modificarán en Parte 4B

- **Nuevos:**
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Basement.cs`
  - `Assets/_Project/Code/World/Interaction/BasementWaterSettings.cs` (ScriptableObject)
  - `Assets/_Project/Code/World/Interaction/BilgePumpPanel.cs` (panel de achique autoritativo + `FloodedWaterZone`)
  - `Assets/_Project/Code/World/Ambience/WaterRippleZone.cs` (ondas y chapoteos reales de jugadores/criaturas)
  - `Assets/_Project/Code/Tests/EditMode/World/BasementWaterTests.cs` (lógica pura del nivel de agua y ruido)
  - `Assets/_Project/Code/Tests/PlayMode/BasementTests.cs` (todos los tests de Parte 4B)
- **Modificados:**
  - `Assets/_Project/Code/Players/Noise/PlayerNoiseEmitter.cs` (amplificación de ruido al pisar `FloodedWaterZone`)
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Lab.cs` (llamadas a `BuildBasementShell` / `BuildBasement`)
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Wings.cs` (huecos reales en losas de Bombas y Dormitorios, recolocación de 2 bidones)
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Creature.cs` (ampliación vertical del NavMesh + rondas en Sótano)
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Scatter.cs` (`FloorIndex` con `-1` + zona `Sotano`)
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Containers.cs` (contenedores del Sótano)
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Notes.cs` (notas del Archivo hundido)
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Plans.cs` + `Tools/generate-textures.py` (plano `plan_sotano` y carteles `sotano`)
  - `Assets/_Project/Code/Missions/Network/LabMission.cs` (y `AutoplayBot.cs` si procede para `y = -4`)
