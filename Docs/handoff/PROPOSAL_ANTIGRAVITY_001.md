# Propuesta funcional de ampliación y rediseño — Laboratorio subterráneo (`Lab_01`)

- **Documento:** `Docs/handoff/PROPOSAL_ANTIGRAVITY_001.md`
- **Autor:** Antigravity (colaborador de diseño técnico)
- **Destinatario:** Responsable del proyecto y Claude Code (integrador)
- **Rama de trabajo:** `gemini/pruebas`
- **Estado:** Abierto · **Borrador para revisión** (no es una decisión oficial ni autorización de implementación)
- **Fuente de verdad:** [`Docs/DECISIONS.md`](../DECISIONS.md) (esta propuesta no modifica ninguna decisión oficial)

---

## 0. Alcance, base comprobada y conflicto documentado

Esta propuesta define un plano funcional para ampliar y reorganizar los dos pisos de `Lab_01` a partir del greybox existente (`D-15`), sosteniendo el flujo:

> **Intro sincronizada (votación unánime para omitir) → Tarjeta roja → Zonas de seguridad y herramientas → Tarjeta negra + Credencial → Sala final y Fusible → Instalación del fusible → Tres generadores en ubicaciones variables → Vuelve la luz → Ascensor y huida.**

### Reglas del proyecto respetadas
- Sin Imitador ni engaños basados en voces (`C-03`, `K-01`).
- Memoria de criaturas reiniciada entre partidas (`D-10`); solo aprendizaje durante la partida.
- Frontera estricta de percepción: las criaturas actúan únicamente sobre estímulos físicos percibidos; no leen interfaz, pings (`C-04`), inventario, objetivos ni chat de voz (`C-06`).
- Autoridad del host sobre votación, inventario, cerraduras, semilla de reparto, generadores, energía y extracción (`T-03`).

### Conflicto con `Docs/DECISIONS.md` (documentado, NO resuelto aquí)
- **Conflicto D-06 (criaturas simultáneas):** la propuesta conversada contempla elegir criaturas y hasta **3 activas simultáneamente** con sistema de reserva por turnos. Sin embargo, **`Docs/DECISIONS.md` D-06**, `Docs/GDD.md` y `Docs/SCOPE.md` limitan actualmente v1.0 a un máximo de **2 criaturas simultáneas** (1 en solitario y dificultades bajas), y **`D-14`** prohíbe la combinación *Residente + Trepador*.
- **Posición de esta propuesta:** el **sistema de encuentros, selector de criaturas y rotación de reserva quedan fuera del alcance** de este documento. El diseño espacial propuesto aquí busca ofrecer bucles y alternativas suficientes para 1–6 jugadores sin depender de cambiar `D-06` ni `D-14`. Cualquier cambio al límite de criaturas requiere aprobación formal previa en `Docs/DECISIONS.md`.

---

## 1. Resumen de la escena existente (`Lab_01`)

### Lo comprobado en el repositorio
La escena `Assets/_Project/Scenes/Lab_01.unity` se genera íntegramente por código desde `Assets/_Project/Code/DebugTools/Editor/Art/`:
- `PrototypeAssetBuilder.Lab.cs`: esclusa de entrada y zonas base **A–G** (planta baja, `y = 0 m`), puertas, 1 generador único (`NetworkGenerator`), consolas de entrada/extracción, ascensor (`NetworkElevator`, `arrivalSeconds = 20 s`), iluminación y atmósfera.
- `PrototypeAssetBuilder.Wings.cs`: alas perimetrales **H–K** (planta baja) que cierran bucles con A–G, las 3 consolas de sistemas actuales (`Consola_Filtracion` en H, `Consola_Bombas` en I, `Consola_Criogenia` en K) y **22 escondites** (`HidingSpot`) en planta baja.
- `PrototypeAssetBuilder.Upper.cs`: **2 escaleras** de ida y vuelta (`Escalera_Sur` desde A y `Escalera_Este` desde I Archivo), **7 zonas en planta alta** (`y = 4 m`: `Alta_Recepcion`, `Alta_Quirofano`, `Alta_Deposito`, `Alta_Observacion`, `Alta_Pasillos`, `Alta_Nido`, `Alta_Direccion`), **9 escondites** adicionales (31 en total), rastros de lo ocurrido y **16 rejillas** a ras de suelo (`Rejillas`).
- `PrototypeAssetBuilder.Scatter.cs`, `ItemScatter.cs` y `ScatterPlan.cs`: reparto determinista con semilla sobre superficies planas válidas (0.35–1.25 m) y rincones del suelo en **18 zonas** (excluyendo Contención y Extracción).
- `PrototypeAssetBuilder.Creature.cs` y `DoorNavBlocker.cs`: **9 charcos** con `ScentBreaker` (cortan el rastro), NavMesh completo y recorte automático del NavMesh en puertas con llave, sin energía o remotas (`!door.CreatureCanPass`).
- `LabMission.cs`, `MissionModel.cs` y `KeyLock.cs`: bucle actual `Briefing → FindFuse → DeliverFuse → StartGenerator → RestoreSystems (3 consolas fijas) → ActivateExtraction → WaitForElevator → Gather → Completed/Failed`.

### Limitaciones del mapa y sistemas actuales frente al flujo objetivo
1. **Un solo nivel de cerradura y una sola llave:** actualmente solo existen dos puertas con llave (`Puerta_D-E_Llave` y `Puerta_Alta_Direccion`) que comparten la misma `Llave` no consumible (`KeyLock`). `KeyLock` solo valida **un** `ItemDefinition` por puerta; no soporta aún la doble validación (*Tarjeta negra + Credencial*) ni tarjetas por nivel (roja vs. negra).
2. **Misión actual en orden inverso al nuevo objetivo:** hoy el fusible se busca desde el minuto 1 en cualquier zona abierta para arrancar **un único generador** fijo en Zona E, y después se pulsan 3 consolas fijas. El nuevo flujo exige primero progresión por credenciales (roja → negra + credencial) para llegar a una **sala final** donde está el fusible, y luego activar **3 generadores variables** repartidos en ambos pisos para que vuelva la luz.
3. **Aleatoriedad sin jerarquía de acceso:** `ScatterPlan` solo distingue `Locked` (bool) y `NearGenerator` (bool). No puede garantizar dependencias en cadena (*Tier 0 → Tarjeta roja → Tier 1 → Tarjeta negra + Credencial → Tier 2 → Fusible*) ni evitar bloqueos con herramientas (desarmador/palanca).
4. **Planta alta infrautilizada en objetivos críticos:** la planta alta tiene gran valor visual y 7 salas (Recepción, Quirófano, Depósito/Morgue, Observación, Pasillos, Nido y Dirección), pero hoy **ningún sistema obligatorio ni generador** obliga a subir allí (solo puede caer un objeto por azar).
5. **Solo un conducto transitable por jugadores:** existe únicamente `Conducto` (agachado, 1.25 m de alto) entre Zona A y Zona C. Las 16 rejillas de `BuildVents()` no son túneles físicos, sino puntos de salto temporizado usados exclusivamente por `ClimberBrain` (`CreatureState.Duct`).
6. **Sin intro sincronizada ni votación de omisión:** actualmente los jugadores aparecen directamente en la esclusa de Zona A y abren `Puerta_Acceso` pulsando `Consola_Entrada`.
7. **Peligros ambientales incompletos:** existen 9 charcos con `ScentBreaker`, pero los cristales del suelo en Zona F (Contención) son solo geometría estática sin emisor de ruido, y no existen latas/objetos sueltos ni cápsulas criogénicas interactivas/easter egg.
8. **Presión sobre el inventario de 4 huecos:** hoy `InventoryModel` tiene 4 huecos (2 ocupados de inicio por Linterna + Batería). Añadir tarjeta roja, tarjeta negra, credencial, fusible y herramientas agravará la gestión si no se decide qué ocupa hueco.

---

## 2. Flujo del mapa (inicio hasta ascensor)

### 2.1 Secuencia de inicio y votación unánime (**propuesta**)
1. **Esclusa cerrada (Zona A — Esclusa de servicio):** los jugadores conectan en el lobby y aparecen en la esclusa de servicio mientras la compuerta exterior/de acceso se abre lentamente (transición visual sincronizada por el host).
2. **Texto breve en pantalla:** presenta el incidente del laboratorio (texto definitivo pendiente de redacción), el motivo de la incursión y el primer objetivo claro: **«Encuentra la tarjeta roja de seguridad»**.
3. **Votación unánime para omitir:**
   - Cada jugador puede votar o cancelar su voto pulsando **B** (Xbox), **○** (PlayStation) o **Enter** (teclado).
   - El indicador de omisión se divide en tantos segmentos iguales como jugadores conectados (`1/N .. N/N`).
   - El **host** valida cada solicitud de voto/cancelación y replica el estado a todos.
   - Solo al llegar a `N/N` se corta la secuencia y se entrega el control a todos a la vez; si no hay unanimidad, la intro termina de forma natural sin dejar a nadie bloqueado.
4. Al finalizar la intro (o abrir la compuerta de servicio), se abre el acceso a **Zona A — Control de Seguridad** y comienza la exploración libre en Tier 0.

### 2.2 Recorrido macro de la misión

```mermaid
flowchart TD
    S["Inicio: Esclusa de servicio (Intro + Votación)"] --> T0["Tier 0 — Zonas abiertas iniciales\n(Seguridad, Pasillo, Vestuarios/Dormitorios,\nAlmacén, Recepción y Depósito planta alta)"]
    T0 -->|"Buscar en superficies preparadas"| KR["Tarjeta Roja de Seguridad"]
    KR -->|"Abre puertas rojas\n(criaturas no pueden abrirlas)"| T1["Tier 1 — Zonas de Seguridad\n(Laboratorio/Despacho, Bombas/Archivo,\nCriogenia, Quirófano, Observación, Taller [propuesta])"]
    T1 -->|"Recorridos distintos\n+ herramientas opcionales/necesarias"| KNC["Tarjeta Negra + Credencial\n(siempre en alas/pisos distintos)"]
    T1 -.->|"Herramientas (desarmador / palanca)"| H["Accesos preparados y atajos\n(nunca encerrados tras sí mismos)"]
    KNC -->|"Doble lector en puerta blindada"| T2["Tier 2 — Sala Final (Núcleo / Dirección Segura)\n(protegida por Tarjeta Negra + Credencial)"]
    T2 --> F["Fusible Principal"]
    F -->|"Instalar en Cuadro Maestro\n(Zona E — Central Eléctrica)"| GEN["Habilita 3 Generadores activos\n(elegidos por semilla entre 6 puntos\nrepartidos en Planta Baja y Planta Alta)"]
    GEN -->|"Encender los 3 generadores"| PWR["Vuelve la luz en el laboratorio\n+ se habilitan puertas de Extracción"]
    PWR -->|"Pulsar Consola de Extracción (Zona G)"| LIFT["Llamada al Ascensor (huida final)"]
    LIFT --> ESC["Todos los vivos en el Ascensor → Escape"]
```

### 2.3 Rutas principales y alternativas (garantía de doble salida)
El diseño conserva la regla ya presente en `Lab_01` de **evitar callejones sin salida** en las zonas principales:
- **Planta baja (anillos exteriores e interiores):**
  - Eje central: `Zona A (Seguridad)` ↔ `Zona B (Pasillo)` ↔ `Zona F (Contención)` ↔ `Zona G (Extracción)`.
  - Bucle oeste: `Zona A` ↔ `Zona H (Vestuarios/Dormitorios)` ↔ `Zona C (Laboratorio)` ↔ `Zona K (Criogenia)` ↔ `Zona F`.
  - Bucle este: `Zona A` ↔ `Zona D (Almacén)` ↔ `Zona I (Bombas/Archivo)` ↔ `Zona J (Invernadero)` ↔ `Zona G`, más cruce `D ↔ E (Central)` ↔ `B` e `I ↔ E`.
- **Conexiones verticales entre pisos:**
  - `Escalera_Sur` (existente: `Zona A` ↔ `Alta_Recepcion`).
  - `Escalera_Este` (existente: `Zona I Archivo` ↔ `Alta_Pasillos / Cruce Este`).
  - **Propuesta de tercer enlace vertical (escalera de servicio noroeste):** `Escalera_Noroeste` (**propuesta**) entre `Zona K (Criogenia)` o `Zona C (norte)` y una ampliación oeste de la planta alta (`Alta_CuartoTecnico` / `Alta_Observacion`), para evitar que la huida desde el cuadrante noroeste dependa únicamente de cruzar todo el mapa hasta las escaleras sur o este.
- **Rutas de riesgo (conductos):** 3 conductos cortos y ruidosos (detallados en §6) que permiten rodear una amenaza sin saltarse nunca las puertas de tarjeta.

---

## 3. Tabla de zonas propuestas (Planta Baja y Planta Alta)

> **Leyenda de estado:** **Existente** = comprobada en `Lab_01` · **Existente (rediseñada)** = ya existe en `Lab_01`, cambia rol/acceso/conexión · **Propuesta** = sala o enlace nuevo.

### Planta Baja (`y = 0 m`)

| Zona | Estado | Función principal | Acceso requerido | Salidas / conexiones | Posibles objetos (según tier) | Pistas de lore y ambiente |
|---|---|---|---|---|---|---|
| **Esclusa de servicio** (sur de Zona A) | Existente (rediseñada) | Intro sincronizada, votación de omisión y salida inicial | Ninguno (se abre al finalizar intro) | Hacia Seguridad (A) | Ninguno crítico | Compuerta abriéndose, tablón de protocolo, pósteres de ruido y rastro |
| **A — Control de Seguridad** | Existente (rediseñada) | Hub sur y primer punto de orientación | Tier 0 (abierto) | Esclusa, Pasillo (B), Almacén (D), Vestuarios (H), `Escalera_Sur`, **Conducto 1** (hacia Dormitorios/Lab) | Batería, **Tarjeta roja** (opcional, baja prob. o pista hacia dónde está) | Monitor con registro del último turno, arco de control, rastro hacia la escalera |
| **B — Pasillo Central** | Existente | Columna vertebral de tránsito y tensión | Tier 0 (abierto) | Seguridad (A), Almacén (D), Central (E), Laboratorio (C, puertas rojas), Contención (F, energía) | Batería (rincones) | Luces de emergencia rojas, marcas de arrastre y garras |
| **D — Almacén** | Existente (rediseñada) | Exploración inicial, recursos y ruido | Tier 0 (abierto) | Seguridad (A), Pasillo (B), Bombas (I, puerta roja), atajo a Central (E, **puerta de herramienta/palanca** en lugar de llave única) | **Tarjeta roja**, **Palanca / Desarmador** (Tier 0), baterías | Estanterías volcadas, panel metálico, albarán de envíos de cápsulas |
| **H — Vestuarios y Dormitorios** | Existente (rediseñada) | Exploración inicial, escondites y **punto candidato de Generador** | Tier 0 (abierto; puerta hacia C es **puerta roja**) | Seguridad (A), Laboratorio (C, puerta roja), **Conducto 1** | **Tarjeta roja**, **Desarmador**, baterías | Duchas con charco (`ScentBreaker`), taquillas abiertas, nota personal de técnico |
| **E — Central Eléctrica (Cuadro Maestro)** | Existente (rediseñada) | Instalación del **Fusible** (habilita los 3 generadores) + **Generador candidato #1** | Tier 0 desde B; atajo desde D por herramienta; puerta a I | Pasillo (B), Almacén (D), Archivo (I) | Batería, herramienta | Esquema de red eléctrica en pared señalando dónde están los generadores auxiliares |
| **C — Laboratorio Principal y Despacho** | Existente (rediseñada) | Zona de seguridad central; búsqueda de credenciales y pistas | **Tier 1 (Tarjeta Roja)** en todas sus puertas (B-C Sur, B-C Norte, H-C) y rejilla sellada en Conducto 1 | Pasillo (B ×2), Dormitorios (H), Criogenia (K), **Conducto 2** (hacia Bombas/Almacén) | **Tarjeta negra** o **Credencial**, **Cámara nocturna**, baterías | 3 tanques de especímenes, despacho acristalado con informes del incidente |
| **I — Bombas y Archivo** | Existente (rediseñada) | Zona de seguridad este; pasillos estrechos + **Generador candidato #2** | **Tier 1 (Tarjeta Roja)** en `Puerta_D-I` y `Puerta_E-I` | Almacén (D), Central (E), Invernadero (J), `Escalera_Este`, **Conducto 2** | **Tarjeta negra** o **Credencial**, **Taser / Pistola de dardos**, baterías | Charco en bombas, estanterías cerradas del archivo con informes de seguridad |
| **K — Criogenia** | Existente (rediseñada) | Terror ambiental fuerte, lore principal + **Generador candidato #3** | **Tier 1 (Tarjeta Roja)** (desde C) | Laboratorio (C), Contención (F, energía), **`Escalera_Noroeste` (propuesta)** | **Credencial** o **Tarjeta negra**, batería | **Cápsulas criogénicas con sujetos deformados** (+ easter egg raro), registros de criogenia |
| **J — Invernadero** | Existente (rediseñada) | Ruta alternativa iluminada en violeta y peligro ambiental (agua/cristal) | **Tier 1 (Tarjeta Roja)** (desde I Archivo) | Archivo (I), Extracción (G, energía tras los 3 generadores) | Batería, **Pistola de dardos / Cámara nocturna** | Jardineras húmedas con charco, cristales rotos de lámparas, informe botánico/biológico |
| **L — Taller de Mantenimiento** | **Propuesta** | Sala intermedia entre Almacén (D) y Bombas (I) enfocada en herramientas y pistas de conductos | Tier 0 desde D (acceso parcial) / **Puerta o rejilla de herramienta** hacia I | Almacén (D), Bombas (I), acceso técnico a **Conducto 2** | **Desarmador**, **Palanca**, pilas, plano de conductos | Banco de trabajo, tablero de herramientas incompleto, nota de mantenimiento sobre fugas |
| **F — Contención** | Existente (rediseñada) | Antesala de alto riesgo hacia extracción; cristales rotos en el suelo | Energía (3 generadores activos) desde B y K | Pasillo (B), Criogenia (K), Extracción (G) | Batería de emergencia | Celda central abierta con **cristal roto ruidoso** (propuesta), marcas de fuga |
| **G — Extracción (Ascensor)** | Existente | Llamada al ascensor y punto de escape final | Energía (3 generadores activos) desde F y J | Contención (F), Invernadero (J), Cabina del Ascensor | Ninguno crítico | Consola de extracción, sirena/luces de llegada del ascensor, barandillas |

### Planta Alta (`y = 4 m`)

| Zona | Estado | Función principal | Acceso requerido | Salidas / conexiones | Posibles objetos (según tier) | Pistas de lore y ambiente |
|---|---|---|---|---|---|---|
| **`Escalera_Sur` y `Escalera_Este`** | Existente | Enlaces verticales principales entre pisos | Tier 0 (`Escalera_Sur`) · Tier 1 (`Escalera_Este`, sale desde Archivo I) | Planta baja ↔ Planta alta | Ninguno | Huellas, restos de arrastre, carteles claros de planta |
| **`Escalera_Noroeste`** | **Propuesta** | Tercer enlace vertical para cerrar bucle oeste en planta alta | **Tier 1 (Tarjeta Roja)** (desde Criogenia K o Laboratorio norte) | Criogenia (K) ↔ `Alta_Subestacion` (propuesta) / `Alta_Observacion` | Ninguno | Escalera metálica angosta, tuberías con vapor frío |
| **Recepción Alta (`Alta_Recepcion`)** | Existente | Entrada sur de planta alta; exploración inicial | Tier 0 (desde `Escalera_Sur`) | `Escalera_Sur`, Quirófano, Pasillo Alto | **Tarjeta roja**, baterías | Escritorio de recepción, silla de ruedas, registro de visitas y evacuación |
| **Depósito / Morgue (`Alta_Deposito`)** | Existente (rediseñada) | Exploración inicial/tensión + recurso de agua (`ScentBreaker`) | Tier 0 (desde Pasillo Alto sur) | Pasillo Alto, Observación (puerta roja hacia norte) | **Tarjeta roja**, herramienta, batería | Nichos frigoríficos, camillas cubiertas, etiquetas de sujetos |
| **Pasillos Altos y Cruce Este (`Alta_Pasillos`)** | Existente | Distribución de planta alta y enlace con la sala final | Tier 0 en tramo sur · **Tier 1 (Tarjeta Roja)** en compuerta divisoria norte | Recepción, Depósito, Observación, Nido, `Escalera_Este`, Sala Final (Dirección Segura) | Batería | Dibujos en paredes, marcas de garras, luces parpadeantes |
| **Quirófano (`Alta_Quirofano`)** | Existente (rediseñada) | Zona de seguridad médica; riesgo alto y pistas de experimentos | **Tier 1 (Tarjeta Roja)** (desde Recepción) | Recepción, Nido, **Conducto 3** (hacia Observación/Pasillo) | **Tarjeta negra** o **Credencial**, **Taser / Dardos** | Mesa quirúrgica con foco autónomo, informe médico del sujeto |
| **Observación (`Alta_Observacion`)** | Existente (rediseñada) | Zona de seguridad + **Generador candidato #4** | **Tier 1 (Tarjeta Roja)** (desde Depósito y Pasillo Alto) | Depósito, Pasillo Alto, `Alta_Subestacion` (propuesta), **Conducto 3** | **Credencial** o **Tarjeta negra**, cámara nocturna, batería | Cabina acristalada con monitores, batas colgantes, dibujos en torno a la silla |
| **Nido (`Alta_Nido`)** | Existente (rediseñada) | Zona de máximo peligro ambiental y atajo arriesgado + **Generador candidato #5** (en anexo técnico o rincón despejado) | **Tier 1 (Tarjeta Roja)** (desde Quirófano y Pasillo Alto) | Quirófano, Pasillo Alto | **Tarjeta negra** o equipo táctico (alto riesgo / alta recompensa) | Crecimientos orgánicos, capullos, luz rojiza propia, latas/escombros sonoros |
| **Subestación Alta (`Alta_Subestacion`)** | **Propuesta** | Sala técnica al oeste de Observación; **Generador candidato #6** y cierre de bucle con `Escalera_Noroeste` | **Tier 1 (Tarjeta Roja)** | Observación, `Escalera_Noroeste` (propuesta) | Batería, herramienta de respaldo | Cuadros de alta tensión, zumbido latente, plano de circuitos de ambos pisos |
| **Sala Final — Dirección Segura (`Alta_Direccion` ampliada)** | Existente (rediseñada) | **Área final cerrada por doble credencial** que resguarda el **Fusible Principal** | **Tier 2 (Tarjeta Negra + Credencial juntas)** en lector doble | Cruce Este (`Alta_Pasillos`) + **salida de emergencia unidireccional (propuesta)** hacia Pasillo Alto norte para evitar encerrona | **Fusible Principal** (garantizado aquí en puntos preparados dentro de la sala) | Despacho blindado, caja de seguridad abierta, informe final del director sobre el incidente |

> **Nota de seguridad de diseño:** al añadir una **puerta de salida de emergencia unidireccional** (se abre solo desde dentro, por ejemplo con barra antipánico) en la Sala Final (`Alta_Direccion`), el equipo no queda atrapado en un callejón sin salida al recoger el fusible.

---

## 4. Aleatoriedad segura (puntos preparados y grafo de dependencias)

### 4.1 Niveles de acceso (*Access Tiers*) y regla antienclavamiento
Para sustituir el booleano simple `Locked` de `ScatterPlan.cs`, se propone etiquetar cada punto preparado (`Spot`) con:
- `Zone`: identificador de sala.
- `Floor`: `Ground` (`0`) o `Upper` (`1`).
- `Tier`: nivel mínimo requerido para llegar caminando al punto:
  - **`Tier 0` (Inicial):** accesible al terminar la intro sin llaves ni herramientas (Seguridad A, Pasillo B, Almacén D, Vestuarios/Dormitorios H, Central E, Taller L entrada, Recepción Alta, Depósito/Morgue Alta, Pasillo Alto sur).
  - **`Tier 1` (Seguridad — requiere Tarjeta Roja):** Laboratorio/Despacho C, Bombas/Archivo I, Criogenia K, Invernadero J, Quirófano, Observación, Nido, Subestación Alta.
  - **`Tier 1B` (Acceso de herramienta — requiere Desarmador o Palanca):** compartimentos técnicos o atajos concretos (p. ej. atajo D↔E o caja cerrada en Taller/Bombas).
  - **`Tier 2` (Área Final — requiere Tarjeta Negra + Credencial):** Sala Final (`Alta_Direccion` ampliada).
  - **`Tier 3` (Post-energía — requiere 3 Generadores activos):** Contención F y Extracción G (nunca alojan objetos necesarios para llegar a los generadores).
- `Surface`: tipo de mueble legible (`Desk`, `Shelf`, `Crate`, `Bench`, `Cabinet`, `Tray`) validado con la misma comprobación de apoyo/visibilidad de pie que ya usa `PrototypeAssetBuilder.Scatter.cs` (`Rests()`).

### 4.2 Reglas deterministas de reparto en el host (por semilla)
El host ejecuta el reparto una sola vez al iniciar la partida usando la semilla de sesión, en este orden estricto:

1. **Tarjeta Roja → solo `Tier 0`:**
   - Candidatos recomendados (superficies visibles y con contraste): escritorio de Seguridad (A), estantería principal de Almacén (D), banco/mesa común de Dormitorios (H), mostrador de Recepción Alta, mesa de trabajo de Depósito/Morgue Alta.
   - **Garantía:** jamás aparece en `Tier 1`, `Tier 1B`, `Tier 2` ni `Tier 3`.
2. **Herramientas (Desarmador / Palanca) → solo `Tier 0` o `Tier 1` SIN requisito de herramienta:**
   - Nunca pueden aparecer en `Tier 1B` (detrás de una rejilla o puerta que exija esa misma herramienta ni otra herramienta en ciclo).
   - Ubicaciones naturales: banco del Taller (L), estanterías/cajas de Almacén (D), mesa de Central Eléctrica (E), banco de mantenimiento de Bombas (I), estante de Recepción/Depósito.
3. **Tarjeta Negra y Credencial → ambas en `Tier 1`, obligatoriamente en recorridos distintos:**
   - Se dividen las salas `Tier 1` en dos bloques o cuadrantes opuestos:
     - **Recorrido A (Piso Bajo / Oeste-Norte):** Laboratorio/Despacho (C) o Criogenia (K).
     - **Recorrido B (Piso Este / Planta Alta):** Archivo/Bombas (I), Invernadero (J), Quirófano, Observación o Nido.
   - Regla: **si la Tarjeta Negra cae en Planta Baja, la Credencial se prioriza en Planta Alta (o en el ala opuesta a ≥ 25 m de distancia)**, nunca en la misma sala ni en salas contiguas inmediatas.
   - Superficies concretas: escritorio del Despacho (C), escritorio del Archivo (I), consola/mesa auxiliar de Criogenia (K), bandeja/banco de Quirófano, escritorio de la cabina de Observación, estantería de Invernadero (J).
4. **Fusible Principal → únicamente en `Tier 2` (Sala Final — Dirección Segura):**
   - Entre 3 y 4 superficies preparadas dentro de la Sala Final (escritorio del director, estantería norte, estantería este, caja técnica junto al armario), todas visibles al entrar con linterna.
5. **Equipo táctico (Cámara nocturna, Taser, Pistola de dardos) y Baterías:**
   - Se reparten después en zonas no ocupadas por objetos críticos (`Tier 0` y `Tier 1`), evitando que dos objetos críticos compartan la misma superficie o sala.
   - Batería extra garantizada cerca del inicio o primer tercio para evitar bloqueos por oscuridad.

### 4.3 Validación automática de completabilidad (comprobación lógica en el host y EditMode)
Antes de aceptar una configuración de semilla (y en pruebas EditMode), una función pura en C# simula la alcanzabilidad por capas:
1. Desde `Esclusa` (`Tier 0`) debe existir camino libre hasta **Tarjeta Roja** y hasta al menos una copia de cada **herramienta** necesaria.
2. Con `Tier 0 + Tarjeta Roja` debe existir camino libre hasta **Tarjeta Negra** y **Credencial**, en zonas distintas.
3. Con `Tier 0 + Tarjeta Roja + Tarjeta Negra + Credencial` debe existir camino libre hasta **Sala Final** y el **Fusible**.
4. Ningún punto elegido puede compartir `Zone` entre dos objetos críticos (excepto el Fusible, que tiene su sala exclusiva `Tier 2`).

---

## 5. Generadores variables (selección de 3 en ambos pisos)

### 5.1 Relación con el Fusible Principal
- El **Fusible Principal** se coloca en el **Cuadro Maestro de Zona E (Central Eléctrica)** — equivalente ampliado del `FuseSocket` actual.
- Al instalar el fusible, el circuito auxiliar queda alimentado y **habilita los 3 generadores elegidos** para esa partida (antes de instalar el fusible, intentar interactuar con un generador responde *«Sin puente de energía: instala el fusible en la Central»*).
- Cuando los **3 generadores** están en marcha:
  1. Se encienden las luces generales del laboratorio (`PoweredLights` + `PoweredAmbient`).
  2. Se desbloquean las puertas correderas de Contención (`Puerta_Contencion`, `Puerta_K-F`) y Extracción (`Puerta_J-G`).
  3. Se habilita `Consola_Extraccion` en Zona G para llamar al ascensor.

### 5.2 Los 6 puntos candidatos preparados (3 en Planta Baja, 3 en Planta Alta)

| ID | Piso | Zona | Superficie / ubicación prevista | Accesibilidad tras fusible | Riesgo / rasgo distintivo |
|---|---|---|---|---|---|
| **GEN-B1** | Baja | **E — Central Eléctrica** (esquina noreste) | Zócalo industrial existente | Tier 0 | Más seguro; sirve como ancla legible, pero con menor prioridad si se busca tensión |
| **GEN-B2** | Baja | **H — Dormitorios / Filtración** (pared este) | Junto a los depósitos de filtración actuales | Tier 0 | Cercano al ala oeste; ruido del arranque atrae por dos puertas |
| **GEN-B3** | Baja | **I — Sala de Bombas** (lado este) | Junto al cuadro eléctrico actual de Bombas | Tier 1 (Tarjeta Roja ya obtenida) | Zona estrecha con charcos y tuberías; dos salidas hacia D y Archivo |
| **GEN-B4** | Baja | **K — Criogenia** (extremo norte) | Junto a los racks del muro norte | Tier 1 | Lejos de Central; ambiente helado, alto riesgo al estar cerca de Contención |
| **GEN-A1** | Alta | **Observación (`Alta_Observacion`)** (anexo técnico / rincón suroeste) | Muro técnico junto a cabina | Tier 1 | Visibilidad amplia tras cristales; obliga a subir al piso superior |
| **GEN-A2** | Alta | **Subestación Alta (`Alta_Subestacion`, propuesta)** o **anexo de `Alta_Nido`** | Panel de alta tensión junto a escalera noroeste / corredor este | Tier 1 | Zona oscura y tensa; cerca de escalera de escape |

*(Si se mantiene inicialmente el perímetro actual sin construir aún `Alta_Subestacion`, el 6.º punto candidato puede situarse en `Alta_Deposito` o en el cruce técnico junto a `Escalera_Este`.)*

### 5.3 Reglas de selección de los 3 generadores por semilla
1. **Reparto obligado entre pisos:** siempre se eligen **2 en Planta Baja + 1 en Planta Alta**, o **1 en Planta Baja + 2 en Planta Alta** (nunca los 3 en el mismo piso).
2. **Separación mínima:** no se eligen dos generadores en zonas adyacentes directas (por ejemplo, evitar `GEN-B1 Central` + `GEN-B3 Bombas` sin separación, o exigir una distancia mínima en el grafo de zonas ≥ 2 salas).
3. **Alcanzabilidad garantizada:** todos los puntos candidatos pertenecen a `Tier 0` o `Tier 1` (nunca `Tier 3` Contención/Extracción), de modo que tras obtener la Tarjeta Roja y colocar el Fusible **los 3 son siempre alcanzables**.
4. **Señales ambientales sin marcador GPS en HUD:**
   - Al instalar el fusible en el **Cuadro Maestro (Zona E)**, un **panel esquemático en la pared** enciende 3 pilotos ámbar/rojos indicando qué sectores están pendientes (p. ej. *BOMBAS · CRIOGENIA · OBSERVACIÓN*), igual que hoy `LabMission` nombra sectores en texto sin dar coordenadas exactas.
   - En cada pasillo principal, **cables gruesos de alimentación con pilotos intermitentes** y un **zumbido eléctrico apagado / chisporroteo** cerca de los generadores activos guían al jugador al acercarse.
   - Los 3 puntos no elegidos en esa partida aparecen como **carcasas fuera de servicio / desconectadas** (sin interacción ni luz) para no confundir.

---

## 6. Conductos (propuesta de 3 conexiones útiles)

### Aclaración comprobada sobre el estado actual
- Hoy solo existe **1 conducto transitable por jugadores agachados** (`Conducto` A ↔ C, altura 1.25 m).
- **No existe todavía navegación física de criaturas por dentro de conductos transitables:** `ClimberBrain` usa actualmente las 16 rejillas de `BuildVents()` como teletransporte temporizado (`CreatureState.Duct` con `EnterDuct` y `DuctNoise`), mientras las demás criaturas usan `NavMeshAgent` estándar (altura `1.4 m` en `Tracker`).
- Por tanto, hacer que las criaturas entren por una boca física del conducto y avancen por dentro emitiendo señales **requiere trabajo técnico propio** (navegación específica de conducto o tramo dedicado con avance real en el host) y no se da por existente.

### Las 3 conexiones propuestas

| Conducto | Estado | Entrada ↔ Salida | Nivel de acceso y seguridad de progresión | Utilidad táctica | Riesgos y señales previstas |
|---|---|---|---|---|---|
| **Conducto 1 — Servicio Oeste** | Existente (reubicado/ajustado) | **Seguridad (A)** ↔ **Dormitorios (H)** *(en lugar de entrar directo a Laboratorio C, para que no salte la Puerta Roja de C)* | Tier 0 ↔ Tier 0 (rejilla abrible o abierta; no cruza ninguna puerta de tarjeta) | Esquivar una criatura que bloquea la puerta A-H o el Pasillo B | Paso agachado lento (`1.8 m/s`), eco metálico en cada paso; sin espacio para dar la vuelta rápido si algo entra por el otro extremo |
| **Conducto 2 — Mantenimiento Este** | **Propuesta** | **Taller (L) / Almacén (D)** ↔ **Sala de Bombas (I)** | **Rejilla atornillada en ambos extremos:** requiere **Desarmador** para abrirse **o** solo desbloqueable tras abrir `Tier 1` (evita saltarse la Tarjeta Roja si el desarmador está en Tier 0; ver nota abajo) | Ruta secundaria entre el sector sur-este y Bombas/Archivo sin pasar por el cuello de botella de Central (E) | Vapor caliente intermitente que reduce visibilidad; sonido metálico audible al abrir la rejilla y al arrastrarse |
| **Conducto 3 — Ventilación Planta Alta** | **Propuesta** | **Quirófano (`Alta_Quirofano`)** ↔ **Observación (`Alta_Observacion`)** (pasando sobre el Pasillo Alto) | Tier 1 ↔ Tier 1 (ambas salas ya requieren Tarjeta Roja; no rompe progresión) | Permite cruzar de este a oeste en planta alta sin bajar al pasillo central ni atravesar el Nido | Tramo estrecho con poca visibilidad y goteo metálico; si una criatura patrulla el pasillo superior puede oír los golpes en el conducto |

> **Regla crítica anti-salto de progreso:** ningún conducto puede conectar directamente un área `Tier 0` con un área `Tier 1` o `Tier 2` sin el mismo requisito de acceso. Por eso se propone **redirigir el Conducto 1 actual** (hoy A ↔ C) para que una **A ↔ H** (ambas `Tier 0`), o bien mantener A ↔ C pero **con cierre electromagnético vinculado a la Tarjeta Roja** para que no permita entrar al Laboratorio sin la tarjeta.
>
> **Reglas para criaturas en conductos (pendiente de diseño técnico):**
> - La criatura debe entrar visiblemente por una boca preparada, nunca aparecer en mitad del túnel.
> - Mientras recorre el conducto emite **golpes metálicos y respiración/arrastre direccional** audibles tanto dentro como en las salas contiguas.
> - El jugador no puede quedarse indefinidamente dentro como zona segura (es un tramo estrecho con dos bocas y sonido amplificado).

---

## 7. Terror ambiental y lore

### 7.1 Cápsulas criogénicas y *easter egg*
- **Ubicación principal:** **Zona K (Criogenia)** (donde ya existen 4 tanques criogénicos en `BuildZoneK`, uno roto) y **2 cápsulas adicionales propuestas** en **Laboratorio C** (pared oeste) o **Sala de Observación** (planta alta).
- **Decoración:** sujetos experimentales deformados y originales dentro de cápsulas con escarcha, iluminación fría propia y ligeras diferencias entre especímenes (daños de criogenia, etiquetas de lote, tubos rotos).
- ***Easter egg* no letal (propuesta):** si un jugador permanece mirando de cerca una cápsula intacta concreta durante un tiempo prolongado (p. ej. 10–15 s continuos, con probabilidad baja o una sola vez por partida), se dispara un **sobresalto breve no letal** (golpe seco contra el cristal, parpadeo de la luz interna y movimiento súbito del sujeto) que no genera daño, no convierte la cápsula en criatura y no afecta a la IA.

### 7.2 Informes, señales y narrativa ambiental sin pausar la misión
Colocar textos breves legibles en el mundo (etiquetas, notas en mesas, registros en monitores existentes `screen_log`) que cuenten el incidente sin cortar el ritmo:
- **Esclusa / Seguridad (A):** orden de turno y cierre de emergencia (pista sobre la **Tarjeta Roja** y el fallo eléctrico).
- **Almacén (D) / Taller (L):** albarán de recepción de cápsulas y nota de mantenimiento mencionando herramientas y conductos.
- **Laboratorio (C) / Despacho:** informe de comportamiento de los sujetos (insinúa reglas reales del juego: sensibilidad al ruido, efecto del agua sobre el rastro).
- **Criogenia (K) y Depósito/Morgue Alta:** etiquetas de especímenes y fallo de sellado de la celda central de Contención.
- **Quirófano / Observación:** registros médicos + los dibujos infantiles ya existentes en el mapa.
- **Sala Final (Dirección Segura):** último informe del director explicando por qué retiró el **Fusible Principal** y bloqueó los generadores antes de la evacuación fallida.

### 7.3 Peligros ambientales integrados en el recorrido
- **Agua que corta rastros (`ScentBreaker` — ya implementado en 9 charcos):** reforzar su lectura visual y sonora (brillo húmedo en el suelo, goteo visible desde tuberías y chapoteo sutil) en Duchas (H), Laboratorio (C), Bombas (I), Invernadero (J), Depósito y Observación para que los jugadores descubran su utilidad de forma natural.
- **Cristal roto ruidoso (propuesta):** convertir los cristales ya existentes frente a la celda abierta en **Contención (F)** y añadir tramos pequeños en **Invernadero (J)** y **Quirófano** en zonas que emitan un estímulo sonoro alto al cruzarlas (especialmente corriendo, y muy bajo o nulo agachado despacio).
- **Latas y objetos sueltos (propuesta):** grupos discretos cerca de accesos en **Almacén (D)**, **Vestuarios (H)** y **Nido** que al golpearse emitan un ruido débil (menor que el cristal) como señal de tensión.
- **Señales de energía y huida:** al encender cada generador, se encienden progresivamente pilotos de circuito; al completar el tercero, el regreso de la luz dura un instante con parpadeo industrial y activa el aviso hacia Extracción (G). Al llamar al ascensor, el ruido de maquinaria (`StimulusType` alto) y una sirena moderada marcan la huida final.

---

## 8. Riesgos y preguntas abiertas

### Decisiones pendientes que bloquean parte de la implementación
1. **Límite de criaturas y selección (`D-06` y `D-14`):** el conflicto entre 2 simultáneas (oficial) y 3 activas + reserva (propuesta conversada) debe resolverse en `Docs/DECISIONS.md` antes de diseñar el Run Composer o equilibrar el tamaño de los pasillos para 3 amenazas.
2. **Inventario de 4 huecos vs. objetos nuevos:** con 2 huecos ocupados al inicio (Linterna + Batería), sumar Tarjeta Roja, Tarjeta Negra, Credencial, Fusible, Desarmador, Palanca, Cámara nocturna, Taser, Pistola de dardos y Walkie-talkie desbordaría el inventario actual. **Recomendación:** decidir si tarjetas/credenciales pasan a un **llavero aparte** (no ocupan hueco) y si Linterna/Walkie-talkie son equipo dedicado.
3. **Navegación física de criaturas por conductos (§6):** decidir si los conductos serán realmente transitables en tiempo real por criaturas (requiere arquitectura de navegación dedicada) o si solo ciertas criaturas pueden cruzarlos con un tramo lineal autoritativo en el host.
4. **Reglas del Conducto 2 y herramientas:** si el Desarmador está en `Tier 0` y abre un conducto hacia `Bombas (I)` (`Tier 1`), permitiría entrar a `Tier 1` sin la Tarjeta Roja. **Recomendación:** o bien el Conducto 2 solo conecta dos zonas del mismo tier, o sus rejillas se destraban solo para abrir atajos internos después de tener la Tarjeta Roja.
5. **Escenario y generador (`Lab_01`):** hoy toda la escena se regenera con `PrototypeAssetBuilder` (cualquier cambio hecho a mano en `Lab_01.unity` se pierde al regenerar). Debe decidirse si la ampliación seguirá generándose desde `PrototypeAssetBuilder` (dividido en módulos) o si se pasará a escena/prefabs editados a mano.
6. **Proveedor de voz y walkie-talkie (`T-18`, ADR-0006):** pendiente de aprobar proveedor técnico antes de integrar radio y proximidad.
7. **Dardo contra compañeros y *screamer* en multijugador:** definir munición/recarga, si el fuego amigo de dardos es configurable y si un taser/dardo puede interrumpir un *screamer* en curso.
8. **Texto e incidente de la intro (§2):** redactar el guion breve de 2–3 frases que presenta el laboratorio y la búsqueda de la Tarjeta Roja.

---

## 9. Criterios de aceptación (revisión de esta propuesta)

Para aprobar este plano funcional antes de pasar a código o escena, debe verificarse que:

- [ ] **Coherencia con decisiones:** no contradice ninguna regla vigente de `Docs/DECISIONS.md` y deja explícito el conflicto con `D-06` (fuera de alcance).
- [ ] **Cero bloqueos de progresión (*soft-locks*):** en cualquier semilla válida, la Tarjeta Roja siempre está en `Tier 0`, las herramientas nunca quedan detrás del acceso que abren, la Tarjeta Negra y la Credencial siempre están en `Tier 1` en recorridos distintos, y el Fusible siempre está en `Tier 2`.
- [ ] **Doble salida y sin encerronas:** toda zona con objetivo crítico (incluyendo la Sala Final) y ambos pisos cuentan con al menos dos rutas de entrada/salida (evitando cuellos de botella insalvables).
- [ ] **Conductos sin atajos ilegales:** ningún conducto permite entrar a una zona de Tarjeta Roja o Sala Final sin las credenciales correspondientes, y las puertas de tarjeta bloquean el paso a las criaturas (`DoorNavBlocker`).
- [ ] **Generadores balanceados:** los 3 generadores elegidos por semilla siempre se reparten entre Planta Baja y Planta Alta, nunca quedan en zonas bloqueadas por la propia energía y cuentan con señales ambientales para localizarlos sin marcador GPS.
- [ ] **Intro y votación seguras en red:** el host controla la votación unánime (`B` / `○` / `Enter`), permite cancelar el voto y entrega el control al terminar aunque nadie vote.
- [ ] **Propiedad de archivos clara:** ningún agente modifica `Lab_01.unity`, `PrototypeAssetBuilder*` ni `Docs/DECISIONS.md` hasta aprobar las preguntas abiertas de §8 y asignar responsables.
