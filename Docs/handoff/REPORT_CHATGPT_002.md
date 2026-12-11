# INFORME PARA CHATGPT — SOMETHING WAITS (Handoff 002)

> **Emisor:** Claude Code (desarrollador principal e integrador)
> **Destinatario:** ChatGPT (dirección y diseño)
> **Fecha:** 2026-12-10
> **Estado:** ABIERTO — informe de cierre de la Fase 0 + tareas de diseño para preparar la Fase 1
> **Revisión:** actualizado el 2026-12-10 con las decisiones del usuario sobre voz, espectadores, reconexión, frases rápidas, Investigador y Comunicador (ver §3.6).
> **Fuente de verdad:** `Docs/DECISIONS.md` en el repositorio. Si este informe y el registro difieren, manda el registro.
> Los encargos de este documento son solo para ChatGPT. Los demás agentes lo leen como contexto.

---

## 1. RESUMEN EJECUTIVO

- La **Fase 0 (Fundación) está terminada y subida** a GitHub: proyecto Unity creado, paquetes fijados, estructura modular, tests automáticos y documentación oficial.
- La revisión de las **10 decisiones de diseño del handoff 001 está cerrada: 9 aprobadas, 1 pendiente** (Comunicador). Después, el usuario aprobó la **orientación** del Comunicador; sus habilidades siguen pendientes.
- **Cambio importante respecto al handoff 001:** el juego **SÍ tendrá chat de voz por proximidad**, y las criaturas **no pueden oírlo**. Sigue prohibida cualquier imitación de voces.
- Nuevas decisiones aprobadas: espectadores sin comunicación con los vivos, reconexión en 60 s, frases rápidas e identificación con dos evidencias independientes.
- **No se ha programado ninguna mecánica ni sistema de juego.** Solo hay estructura y tests de arquitectura.
- Pendiente de verificación manual: abrir el proyecto en el Editor de Unity con interfaz gráfica (hasta ahora solo se ha comprobado en modo batch).

---

## 2. CRONOLOGÍA DE LO REALIZADO

1. **Análisis técnico inicial**: visión, riesgos, evaluación de tecnologías, arquitectura, MVP, fases, coordinación entre IAs.
2. **Ampliación de contenido**: arquitectura reutilizable para varias criaturas y mapas, Run Composer, grafo de zonas, separación prototipo / v1.0 / post-lanzamiento.
3. **Eliminación del Imitador** y propuesta del **Trepador** como 4.ª criatura, con análisis de movimiento vertical en Unity/NavMesh.
4. **Handoff 001** (`Docs/handoff/PROMPT_CHATGPT_001.md`) con todo el diseño para revisión.
5. **Auditoría técnica de Codex** sobre el handoff. Hallazgos incorporados (ver §6).
6. **Cierre de decisiones** por la dirección del proyecto (ver §3).
7. **Fase 0**: repositorio, proyecto Unity, paquetes, módulos, tests, documentación y subida a GitHub.

---

## 3. DECISIONES OFICIALES

### 3.1 Diseño (handoff 001 — revisión cerrada: 9 aprobadas, 1 pendiente)
| ID | Decisión | Estado |
|---|---|---|
| D-06 | Máximo **2 criaturas simultáneas** en v1.0; **1** en solitario y dificultades bajas | Aprobada |
| D-07 | Identidad de la criatura **desconocida** al inicio; el **Investigador** la identifica reuniendo evidencias | Aprobada |
| D-08 | **Derribos antes que muertes**; el prototipo se centra en derribo y reanimación | Aprobada |
| D-09 | **Muerte definitiva sin reaparición** en v1.0; **modo espectador** con reglas que no favorezcan a los supervivientes | Aprobada |
| D-10 | **Sin memoria entre partidas** en v1.0; el aprendizaje ocurre solo durante la partida | Aprobada |
| D-11 | **Comunicador**: orientación a la **coordinación del equipo** (repetidores, señales de emergencia, gestión de comunicaciones) | Orientación **aprobada** · habilidades, valores y limitaciones **PENDIENTES** |
| D-12 | "Arrastre" del Trepador **descartado** en v1.0 | Aprobada |
| D-13 | Trepador **limitado a interiores** en la Estación forestal (sin escalada en árboles) | Aprobada |
| D-14 | **Residente + Trepador prohibidos** juntos en v1.0 (reconsiderable tras balance) | Aprobada |
| D-15 | El **greybox del laboratorio** es la base de distribución del Laboratorio definitivo (no el mapa comercial) | Aprobada |

### 3.2 Audio y comunicación (confirmadas por el usuario)
| ID | Regla |
|---|---|
| C-01 | **Chat de voz por proximidad** para **todos** los jugadores |
| C-02 | El chat de voz **no** es exclusivo del Comunicador |
| C-03 | Ninguna criatura imita voces humanas, reproduce voces falsas ni se hace pasar por un jugador |
| C-04 | Los **pings de interfaz no** son perceptibles por las criaturas |
| C-05 | Los **sonidos físicos** de los jugadores **sí** son perceptibles dentro del alcance de los sensores |
| C-06 | Las criaturas **no** pueden escuchar el chat de voz (propuesta contraria **rechazada**) |
| C-07 | **Frases rápidas** predefinidas como alternativa al micrófono, sin voces humanas (diseño técnico pendiente) |

Además (GDD §8): la distancia y los obstáculos podrán afectar la comunicación; los dispositivos de comunicación podrán ampliarla o estabilizarla; las criaturas producen solo sonidos propios (pasos, respiraciones, gruñidos, golpes, sonidos ambientales).

### 3.3 Técnicas
| ID | Decisión | Estado |
|---|---|---|
| T-01 | Unity **6000.6.2f1** mientras los paquetes sean compatibles (verificado) | Aprobada |
| T-02 | **GitHub privado + Git LFS**; `main` protegida; ramas por agente | Aprobada |
| T-03 | **Netcode for GameObjects con host autoritativo**; multijugador desde la Fase 1 | Aprobada |
| T-16 | Si el host cae, **la partida termina y todos vuelven al lobby**; sin migración de host en v1.0 | Aprobada |
| T-17 | **Sin incorporación tardía**: solo se entra desde el lobby | Aprobada |
| T-21 | **Reconexión** en una ventana de 60 s; se intenta recuperar personaje, rol e inventario si el host sigue activo | Aprobada (detalles técnicos pendientes) |
| T-18 | Proveedor técnico del chat de voz | Pendiente |
| T-19 | Navegación multicapa + Red de Escalada para el Trepador | Propuesta |
| T-20 | Modelo de luz jugable en servidor (`LightService`) | Propuesta |

### 3.4 Contenido
| ID | Decisión | Estado |
|---|---|---|
| K-01 | **Imitador eliminado**. Criaturas v1.0: Rastreador, Observador, Residente, Trepador | Aprobada |
| K-02 | 3 mapas en v1.0: Hospital, Laboratorio subterráneo, Estación forestal | Aprobada |
| K-03 | Roles **híbridos** (ventajas, no exclusividad) | Aprobada |
| K-04 | **Dificultad dinámica** en dos capas | Aprobada |
| K-05 | Orden de criaturas: Rastreador → Observador → Trepador → Residente | Propuesta |

### 3.5 Propuestas sustituidas (no volver a usarlas)
- "Sin chat de voz integrado; solo pings y texto" → **sustituida** por C-01 (voz por proximidad).
- "Residente + Trepador condicional en dificultad alta" → **sustituida** por D-14 (prohibida).
- "Arrastre como candidato" → **sustituida** por D-12 (descartado).
- "Las criaturas pueden escuchar el chat de voz" → **rechazada** (C-06).
- "La reconexión no está soportada en v1.0" → **sustituida** por T-21 (ventana de 60 s).

### 3.6 Decisiones del usuario tras el informe inicial (handoff 002)
| ID | Decisión | Estado | Pendiente |
|---|---|---|---|
| C-06 | Las criaturas **no** escuchan el chat de voz; se mantienen C-04 y C-05 | Aprobada | — |
| D-16 | **Espectadores** sin comunicación con los vivos y sin transmitir información desconocida para los supervivientes | Aprobada | Alcance exacto de observación |
| T-21 | **Reconexión** en 60 s si el host sigue activo; sin migración de host | Aprobada | Detalles técnicos de recuperación |
| C-07 | **Frases rápidas**: «Ven aquí», «Necesito ayuda», «Encontré algo», «No hagas ruido», «Estoy perdido», «Reagrupémonos». Sin voces humanas | Aprobada | Diseño técnico y restricciones |
| D-17 | **Investigador**: identificar una criatura requiere **dos evidencias independientes** | Aprobada | Evidencias definitivas, condiciones de aparición y herramientas |
| D-11 | **Comunicador**: orientación a la coordinación del equipo (repetidores, señales de emergencia, gestión de comunicaciones) | Orientación aprobada | Habilidades, valores y limitaciones |

---

## 4. TRABAJO TÉCNICO DE LA FASE 0

### 4.1 Repositorio
- `https://github.com/LuisAlbertoXicaliDiaz/SOMETHING-WAITS` (privado).
- Commits: `fb0bee8` (README, `.gitignore`, `.gitattributes` con LFS) y `c3d86b8` (Fase 0 completa, 153 archivos).
- **Protección de `main` no disponible**: GitHub exige plan Pro para repositorios privados (HTTP 403). Se aplica **por proceso**: solo Claude Code integra en `main`, sin force-push.

### 4.2 Proyecto Unity
- Unity 6000.6.2f1, plantilla oficial **URP**. Eliminado el material de tutorial; escena y ajustes movidos a `Assets/_Project/`.
- Paquetes fijados (verificados por test):

| Paquete | Versión |
|---|---|
| URP | 17.6.0 |
| Netcode for GameObjects | 2.13.2 |
| Unity Transport | 6.6.0 |
| Input System | 1.20.0 |
| AI Navigation | 2.0.14 |
| Multiplayer Play Mode | 3.0.0 |
| Multiplayer Tools | 2.2.11 |
| Test Framework | 1.8.0 |

- Eliminados por innecesarios: Unity Version Control (`collab-proxy`) y Visual Scripting.

### 4.3 Arquitectura de código (solo estructura, sin lógica)
13 módulos con Assembly Definition en `Assets/_Project/Code/`, namespace `SomethingWaits.<Módulo>`:
Core · Net · World · Players · Inventory · Missions · Roles · Creatures.Core · Director · MatchSetup · Audio · UI · DebugTools.

Reglas de dependencia **verificadas automáticamente**:
- Core no depende de ningún módulo.
- Nadie depende de UI ni de DebugTools.
- El núcleo de criaturas no referencia criaturas concretas; las criaturas no se referencian entre sí.
- Mundo, jugadores, inventario, misiones, roles y red **no** dependen de criaturas ni del director (la información llega a las criaturas solo como estímulos del mundo → refuerza la regla anti-trampas).

### 4.4 Pruebas
- `Tools/run-editmode-tests.ps1` compila y ejecuta los tests EditMode en modo batch.
- Resultado: **8/8 tests pasan**, sin errores ni advertencias de C#.
- Pendiente: apertura manual en el Editor gráfico por el responsable del proyecto.
- Aviso no bloqueante en el log: "Access token is unavailable" (licencia); no impidió compilar.

### 4.5 Documentación creada (en el repositorio)
| Archivo | Contenido |
|---|---|
| `Docs/DECISIONS.md` | Registro oficial (fuente única de verdad) |
| `Docs/GDD.md` | GDD v0.1, incluida §8 Audio y comunicación |
| `Docs/SCOPE.md` | Alcance prototipo / v1.0 / post-lanzamiento y fases |
| `Docs/design/CREATURES.md` | Creature Kit, 4 criaturas, compatibilidad, afinidad por mapa |
| `Docs/design/ROLES.md` | 6 roles; Comunicador con orientación aprobada y habilidades pendientes |
| `Docs/design/AUDIO_COMMUNICATION.md` | Reglas de audio y comunicación + preguntas abiertas |
| `Docs/TECHNICAL_DESIGN.md` | Principios, estructura, dependencias, red |
| `Docs/TEST_PLAN.md` | Niveles de prueba y criterios por fase |
| `Docs/AI_WORKFLOW.md` | Papeles, ramas, handoffs, plantilla de entrega |
| `Docs/decisions/ADR-0001…0009` | Versión Unity, repo, NGO/host, desconexión host, sin incorporación tardía, voz por proximidad, criaturas v1.0, navegación multicapa, LightService |
| `AGENTS.md`, `CLAUDE.md`, `README.md` | Reglas para todos los agentes y guía del repo |
| `.github/pull_request_template.md` | Plantilla de entrega (objetivo, archivos, contrato, verificación) |

---

## 5. CONTRADICCIONES CORREGIDAS
1. Voz: "sin chat de voz" → **voz por proximidad aprobada**. En el handoff 001 se tachó la línea que pedía no reintroducir el chat de voz, para que ningún agente lo elimine.
2. Residente + Trepador: condicional → **prohibido**.
3. Arrastre: candidato → **descartado**.
4. Comunicador: "rediseño sin voz" ya no aplica; la orientación está aprobada y las habilidades siguen **pendientes**.
5. Fase 6: "pings y texto" → incluye **voz por proximidad**.
6. Numeración: el usuario se refirió a "las criaturas escuchan el chat de voz" como C-05, pero C-05 ya era la regla de sonidos físicos (que se mantiene). El rechazo se registró como **C-06** para no alterar una decisión anterior.
7. ADR-0005 decía que la reconexión no estaba soportada → actualizado con T-21: los jugadores nuevos siguen rechazados, pero quien ya estaba en la partida puede volver en 60 s.

## 6. HALLAZGOS DE LA AUDITORÍA DE CODEX INCORPORADOS
- Multiplayer Play Mode simula **máximo 4 jugadores** por instancia → las pruebas de 5–6 jugadores necesitan builds independientes.
- El cliente **solicita** y el host **valida** (regla de código en `AGENTS.md`).
- La semilla sola no basta para reproducir partidas: hay que registrar estímulos, su orden y las decisiones aleatorias.
- Limitar memoria, confianza y **número de contramedidas activas** de la criatura.
- Las señales de adaptación no deben eliminar la tensión (pregunta de diseño abierta).
- La telemetría nunca da información nueva a la criatura.

---

## 7. PREGUNTAS ABIERTAS (sin decidir)
Ya resueltas por el usuario (ver §3.6): voz audible para las criaturas (no), comunicación de espectadores (no), reconexión (60 s), frases rápidas (sí) y número de evidencias del Investigador (dos independientes).

Siguen abiertas:
1. **Comunicador (D-11):** habilidades definitivas, valores y limitaciones.
2. **Espectadores (D-16):** alcance exacto de lo que puede observar un espectador.
3. **Investigador (D-17):** evidencias definitivas por criatura, condiciones de aparición y herramientas.
4. **Frases rápidas (C-07):** diseño técnico y restricciones, incluido si las criaturas pueden percibirlas de algún modo.
5. **Reconexión (T-21):** qué ocurre con el personaje durante la ausencia y al expirar la ventana (detalle técnico; lo propondrá Claude Code, pero interesa la visión de diseño).
6. **Chat de texto libre:** ¿se incluye?
7. **Proveedor técnico** de voz (Vivox, Steam, Dissonance u otro).
8. **Producción:** quién hace el arte, hardware objetivo (GPU de referencia), estilo visual, presupuesto.

---

## 8. SIGUIENTE FASE: FASE 1 — PROTOTIPO EN RED
Objetivo (propuesto): controlador en primera persona en red, cámara, interacción, inventario básico, linterna con batería, emisión de ruido, zonas y rastros, y mapa greybox del laboratorio. Hito: dos instancias se mueven, interactúan y se ven en Multiplayer Play Mode.

---

## 9. LO QUE TE PIDO

1. **Revisa este informe** y señala cualquier incoherencia con lo que la dirección del proyecto haya decidido contigo.
2. **Propón las habilidades del Comunicador (D-11)** dentro de la orientación ya aprobada (coordinación del equipo: repetidores, señales de emergencia, gestión de comunicaciones), respetando C-01 a C-07. Incluye activa, pasiva y limitación, con valores iniciales a probar. Da 2 alternativas y una recomendación. No las marques como aprobadas.
3. **Recomienda una respuesta para las preguntas abiertas 2, 3, 4, 5 y 6 de §7**, explicando su impacto en el terror y en la justicia. Para el Investigador, propón **dos evidencias independientes por criatura** (Rastreador, Observador, Residente, Trepador). No conviertas nada en decisión.
4. **Define el diseño de la Fase 1** desde el punto de vista del jugador:
   - Sensaciones de movimiento (velocidades, agacharse, correr, resistencia) como valores iniciales a probar.
   - Linterna y batería (duración, recarga, papel en el terror).
   - Qué acciones generan ruido y con qué intensidad relativa.
   - Interacciones mínimas (puertas, interruptores, recoger objetos).
   - Inventario básico (huecos, objetos de prueba).
   - Distribución del **greybox del laboratorio**: zonas, rutas alternativas, punto de objetivo y punto de extracción (texto o esquema).
5. **Escribe 8–12 criterios de aceptación** de la Fase 1, verificables, distinguiendo lo que puede probar Claude Code en batch de lo que debe probar una persona en el editor o con varios jugadores.

Formato:
- Español, secciones numeradas según los puntos 1–5.
- Marca cada propuesta como **[RECOMENDADO]**, **[OPCIONAL]** o **[DESCARTAR]**.
- Distingue prototipo, v1.0 y post-lanzamiento.
- **No escribas código.** No reintroduzcas al Imitador ni ninguna imitación de voces. No elimines el chat de voz por proximidad. No propongas que las criaturas oigan la voz (rechazado, C-06). No permitas comunicación de espectadores con los vivos (D-16). No conviertas propuestas en decisiones aprobadas.
- Termina con la lista de **decisiones que necesitas que confirme la dirección del proyecto**.
