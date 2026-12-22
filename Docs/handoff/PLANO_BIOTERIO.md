# Plano del Bioterio — Ala Norte (Parte 3A)

> **Estado:** Plano técnico para construir en Parte 3B (`PrototypeAssetBuilder.Vivarium.cs`).  
> **Decisiones aplicables:** D-19 (ampliada 2026-12-21: tercera entrada libre desde el Muelle), D-20 (contenedores y objetos), D-21 (escondites con tirada), C-03/C-05 (sin voces falsas; ruidos físicos perceptibles).

---

## 1. Emplazamiento, medidas y comprobación de colisiones

- **Huella principal:** `x = -14.0 … 36.0` (50 m) × `z = 32.0 … 62.0` (30 m) = **1.500 m²** en planta baja (`y = 0.0`, techo `WallHeight = 3.2 m`).
- **Comprobación contra la geometría existente:**
  - **Criogenia (Zona K):** muro norte en `z = 26.0` (`x = -20.0 … -12.0`). Espacio libre de 6 m (`z = 26 … 32`) para el pasillo de la Entrada 1.
  - **Ascensor de extracción:** cabina fija en `x = 9.0 … 13.0`, `z = 26.0 … 29.16`, `y = 0.0 … 2.85`. El muro sur del Bioterio empieza en `z = 32.0`, dejando **2,84 m libres** al norte de la cabina sin tocarla ni taparla.
  - **Invernadero (Zona J):** muro norte en `z = 24.0` (`x = 16.0 … 30.0`). Espacio libre de 8 m (`z = 24 … 32`) para el pasillo de la Entrada 2.
  - **Muelle de carga (Ala E):** muro norte en `z = 22.0` (`x = 36.0 … 66.0`). Contenedor de carga en `x = 53.5 … 59.5, z = 16.2 … 18.6`; `Caja_Muelle_Norte` en `(60.0, 0, 20.8)`; `Emergencia_Muelle_6` en `(51.0, 2.6, 21.82)`; oficina de envíos en `x = 36 … 44`. El hueco de la Entrada 3 se coloca en **`x = 47.5, z = 22.0`**, completamente despejado.
  - **Planta alta (`Upper.cs`):** termina en `z = 10.0` (Subestación en `z = 15.0`, escalera noroeste en `x = -26 … -20, z = 12 … 22`). **Cero interferencias.**
  - **Escenario de cinemática final (`Escape.cs`):** ubicado en `(300, 0, 0)`. **Cero interferencias.**

---

## 2. Las tres entradas y sus cerraduras

| Entrada | Conexión | Pasillo (x, z) | Puertas y cerraduras | Progresión respetada |
|---|---|---|---|---|
| **Entrada 1** | Criogenia ↔ Recepción de animales | `x -14.6 … -12.6`, `z 26.0 … 32.0` (2 × 6 m). Hueco en Criogenia en `x = -13.6, z = 26` (libra los racks en `x -18.3..-17.5` y el bidón en `-19.3`). | Doble puerta: `Puerta_Criogenia-Bioterio` (`z = 26`) con **Tarjeta roja** + `Puerta_Bioterio_Criogenia` (`z = 32`) atrancada con **Palanca** (`consume: false`). | Hoy Criogenia exige `RedKeycard \| Crowbar` (se entra por el Despacho). Con estas dos puertas nadie puede colarse en Criogenia desde el Bioterio sin tener **ambas**. |
| **Entrada 2** | Invernadero ↔ Sala de lavado | `x 25.0 … 27.0`, `z 24.0 … 32.0` (2 × 8 m). Hueco en Invernadero en `x = 26.0, z = 24` (libra la jardinera en `x 19.8..23.8` y los bidones en `x 29.4`). | `Puerta_Invernadero-Bioterio` (`z = 24`) con **Desarmador** (`consume: false`) + `Puerta_Bioterio_Invernadero` (`z = 32`) libre. | El Invernadero exige **Desarmador**: nadie puede entrar a él desde el Bioterio sin tenerlo. |
| **Entrada 3** | Muelle de carga ↔ Sala de lavado | Pasillo en L: `x 46.5 … 48.5, z 22.0 … 38.0` y `x 36.0 … 48.5, z 36.0 … 38.0` (2 m de ancho). Hueco en Muelle en `x = 47.5, z = 22.0`. | `Puerta_Muelle-Bioterio` (`z = 22`) y `Puerta_Bioterio_Muelle` (`x = 36, z = 37`), **ambas siempre abiertas / sin cerradura**. | Cumple D-19 (2026-12-21): acceso libre al Bioterio incluso en solitario sin llaves. |

Las criaturas usan las mismas reglas de `NetworkDoor` + `DoorNavBlocker` que en el resto del mapa.

---

## 3. Distribución de salas (7 salas, todas con ≥ 2 salidas)

| # | Sala | Coordenadas (x, z) | Dimensiones / Área | Salidas (puertas) | Contenido y función |
|---|---|---|---|---|---|
| 1 | **Recepción de animales** | `x -14 … -2`, `z 32 … 46` | 12 × 14 m (168 m²) | 4: Sur (`x -13.6, z 32` Entrada 1), Este (`x -2, z 38` Galería), Norte-O (`x -10, z 46` Cuidador), Norte-E (`x -4, z 46` Frigorífica) | Básculas metálicas, jaulas de transporte apiladas, mostrador de registros, plano del laboratorio. Zona de llegada más tranquila. |
| 2 | **Galería de jaulas** | `x -2 … 22`, `z 32 … 46` | 24 × 14 m (336 m²) | 4: Oeste (`x -2, z 38` Recepción), Este (`x 22, z 38` Lavado), Norte-O (`x 6, z 46` Corrales), Norte-E (`x 16, z 46` Corrales) | Corazón del ala: dos filas de jaulas que forman 3 calles paralelas. Jaulas cerradas, otras reventadas desde dentro, puertas de jaula chirriantes y 2 escondites D-21. |
| 3 | **Sala de lavado** | `x 22 … 36`, `z 32 … 44` | 14 × 12 m (168 m²) | 4: Sur (`x 26, z 32` Entrada 2), Este (`x 36, z 37` Entrada 3), Oeste (`x 22, z 38` Galería), Norte (`x 29, z 44` Quirófano) | Baldosas húmedas, desagües en el suelo, mangueras, charco (`ScentBreaker`) y fugas de vapor (`SteamLeak`). |
| 4 | **Cuarto del cuidador** | `x -14 … -6`, `z 46 … 62` | 8 × 16 m (128 m²) | 2: Sur (`x -10, z 46` Recepción), Este (`x -6, z 54` Frigorífica) | Escritorio, camastro, taquillas, archivador y 2 notas legibles (`ReadableNote`) que narran lo ocurrido con los especímenes. |
| 5 | **Cámara frigorífica** | `x -6 … 4`, `z 46 … 62` | 10 × 16 m (160 m²) | 3: Sur (`x -4, z 46` Recepción), Oeste (`x -6, z 54` Cuidador), Este (`x 4, z 54` Corrales) | Canales colgadas de raíles que tapan la vista y se balancean solo al pasar un jugador o criatura real (`HangingSway`), vaho y luz azulada fría. |
| 6 | **Corrales** | `x 4 … 24`, `z 46 … 62` | 20 × 16 m (320 m²) | 4: Sur-O (`x 6, z 46` Galería), Sur-E (`x 16, z 46` Galería), Oeste (`x 4, z 54` Frigorífica), Este (`x 24, z 54` Quirófano) | Espacio amplio con vallas de barrotes (línea de visión abierta en ambos sentidos), paja, comederos y el **Dispensador de pienso** fijo en `(14, 0, 54)`. |
| 7 | **Quirófano veterinario** | `x 24 … 36`, `z 44 … 62` | 12 × 18 m (216 m²) | 2: Sur (`x 29, z 44` Lavado), Oeste (`x 24, z 54` Corrales) | Mesa veterinaria grande con correas, focos quirúrgicos, vitrina de instrumental, lavabo y rastros de sangre. |

**Superficie total útil:** 1.496 m² (+ ~60 m² de pasillos de enlace).

---

## 4. Recorridos en bucle

- **Bucle exterior completo:** Recepción → Cuidador → Frigorífica → Corrales → Quirófano → Lavado → Galería → Recepción.
- **Bucle central corto:** Galería (puerta oeste) → Corrales → Galería (puerta este) → Galería.
- **Bucle oeste (huida desde Cuidador):** Cuidador → Frigorífica → Recepción → Cuidador.
- **Bucle este (huida desde Quirófano):** Quirófano → Lavado → Galería → Corrales → Quirófano.
- **Bucle entre alas:** Muelle → Entrada 3 → Lavado → Galería → Corrales → Lavado → Muelle (y con llaves/herramientas, enlaza con Invernadero y Criogenia).

Ninguna sala es un callejón sin salida.

---

## 5. Terror, mecánica de juego y rendimiento

- **Terror:**
  - Placas con nombres de animales en las jaulas vacías; la última jaula de la Galería lleva una placa con nombre humano (*«ELENA V.»*).
  - Marcas de cascos y cuernos en las paredes de Corrales y Galería (origen del Cabrío insinuado solo por decorado, sin darle preferencia de patrulla).
  - Canales en la Cámara frigorífica con componente `HangingSway`: solo se balancean por proximidad real de `PreyRegistry` (jugadores) o `CreatureAgent` (criaturas), nunca solas.
  - Ambiente sonoro lejano (golpes metálicos y respiraciones graves no humanas) solo local, sin emitir estímulos ni imitar voces humanas (C-03, C-05). Sin animales vivos.
- **Juego:**
  - **Puertas de jaula chirriantes:** usan `NetworkDoor` (ya soporta abrir normal `DoorOpen` y abrir despacio agachado `DoorSlow`, con ruido percibido por `StimulusService`).
  - **Escondites (D-21):** 4 en total para no volver el ala segura: 2 jaulas practicables en Galería (`HidingKind.Locker`/`Bin` con malla de jaula), 1 taquilla en Cuarto del cuidador y 1 contenedor en Sala de lavado. Usan `HidingSpot` sin tocar porcentajes.
  - **Dispensador de pienso (cebo fijo en Corrales):** nuevo componente `FeedDispenser` (`NetworkInteractable`, host autoritativo) + `FeedDispenserSettings` (ScriptableObject con duración de ruido, intervalo de pulsos de estímulo y tiempo de espera entre usos). Emite `StimulusType.DoorSlam` / ruido fuerte vía `StimulusService.TryEmit` durante unos segundos para atraer criaturas, respeta su enfriamiento y sincroniza estado activo/enfriamiento con `NetworkVariable` entre host y cliente. No añade ningún objeto al inventario.
  - **Contenedores y reparto:** zona `Bioterio` en `Scatter.cs` con `RequiredAccess = None` (accesible por Entrada 3), contenedores variados (jaula con cadena para **Pinzas**, caja para **Palanca**, armario con **Desarmador**, vitrina azul, armario libre) y puntos de ronda (`Ronda_*`) repartidos por las 7 salas.
- **Rendimiento:**
  - Geometría de jaulas y barrotes combinada en pocas mallas compartidas (`PropMesh.Build`) y materiales existentes (`LabMaterials`).
  - Pocas luces con sombra (gestionadas automáticamente por `LampShadows`, presupuesto máximo 7 activas y descarte por paredes).
  - Nuevo componente local `WingVisibility` en la raíz visual del Bioterio (misma técnica que reutilizaremos en el Sótano): desactiva solo `Renderer` y `Light` del ala cuando la cámara local está fuera de su volumen ampliado (+10 m de margen), manteniendo activos todos los colliders, NavMesh y objetos de red.

---

## 6. Lista de archivos que se crearán o modificarán en Parte 3B

- **Nuevos:**
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Vivarium.cs` (construcción completa del ala).
  - `Assets/_Project/Code/World/Interaction/FeedDispenserSettings.cs` (ScriptableObject de balance del dispensador).
  - `Assets/_Project/Code/World/Interaction/FeedDispenser.cs` (dispensador de pienso autoritativo del host).
  - `Assets/_Project/Code/World/Ambience/HangingSway.cs` (balanceo de canales solo ante jugadores/criaturas reales).
  - `Assets/_Project/Code/World/Power/WingVisibility.cs` (apagado local de renderizado y luces cuando no hay nadie cerca).
  - `Assets/_Project/Code/Tests/PlayMode/VivariumTests.cs` (tests de las 3 entradas, cerraduras de Criogenia/Invernadero, navegación de criaturas, objetos, puerta de jaula y dispensador).
- **Modificados:**
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Lab.cs` (llamada a `BuildVivariumShell()` y `BuildVivarium(mission)`).
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Wings.cs` (huecos en muro norte de Criogenia `z = 26` y de Invernadero `z = 24`).
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Dock.cs` (hueco libre en muro norte del Muelle `x = 47.5, z = 22` + cartel hacia Bioterio).
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Creature.cs` (ampliar límites del NavMesh hasta `z = 64`, `ModifierBox` de techos del Bioterio y puntos de ronda).
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Scatter.cs` (añadir zona `Bioterio` con acceso libre y añadirla a `favoredZones`).
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Containers.cs` (contenedores del Bioterio).
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Notes.cs` (notas del Cuarto del cuidador).
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Plans.cs` (ajustar escala y centro del plano de planta baja y añadir `Plano_Bioterio`).
  - `Tools/generate-textures.py` (ampliar `plan_baja` hasta `z = 63`, cartel `sign_bioterio`).
