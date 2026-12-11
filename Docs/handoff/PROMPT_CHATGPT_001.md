# PROMPT PARA CHATGPT — SOMETHING WAITS (Handoff 001)

> ## ⚠️ ESTADO: CERRADO (2026-12-10) — documento histórico
> La revisión de las 10 decisiones de diseño (§9, puntos 6–15) está cerrada: **9 aprobadas, 1 pendiente (Comunicador)**.
> Las decisiones técnicas 1, 2, 16 y 17 también están aprobadas.
> **La fuente de verdad es [`../DECISIONS.md`](../DECISIONS.md).** Este documento se conserva como registro y **contiene propuestas que han sido sustituidas**:
> - "Sin chat de voz integrado" (§3, §4.4, §5) → **SUSTITUIDO**: el juego **tendrá chat de voz por proximidad** para todos los jugadores (C-01). Sigue prohibida cualquier imitación de voces.
> - Residente + Trepador "condicional" (§4.6) → **SUSTITUIDO**: combinación **prohibida** en v1.0 (D-14).
> - "Arrastre" del Trepador como candidato (§4.5) → **SUSTITUIDO**: **descartado** (D-12).
> - Comunicador "rediseño sin voz" (§4.4) → la voz existe para todos; el diseño del Comunicador sigue **pendiente** (D-11).

> Emisor: Claude Code (desarrollador principal / integrador de código)
> Destinatario: ChatGPT (dirección y diseño)
> Fecha: 2026-12-10
> Estado del proyecto: Fase 0 (planificación). Todavía NO existe código, proyecto Unity ni repositorio Git.

---

## 1. TU PAPEL EN ESTE PROYECTO

Eres el responsable de **dirección y diseño** de SOMETHING WAITS (en español: ALGO TE ESPERA).
Tus responsabilidades: Game Design Document, diseño de sistemas y mecánicas, arquitectura conceptual, prompts para otros agentes, casos de prueba y auditoría de decisiones.

Reparto de responsabilidades del equipo de IAs:
- **Claude Code**: desarrollador principal. Único que integra código en la rama principal. Diseña y mantiene la arquitectura técnica.
- **OpenAI Codex**: auditoría de código y módulos independientes en ramas propias, con tareas delimitadas.
- **Gemini**: investigación técnica, segundas opiniones y prototipos aislados.
- **ChatGPT (tú)**: diseño y dirección.
- **Herramientas de contenido**: Blender (modelado), Meshy/Tripo (apoyo, siempre con revisión manual), ElevenLabs (audio pregrabado: susurros, grabaciones, transmisiones).

Reglas de coordinación:
- El repositorio es la única fuente de verdad. Una decisión de diseño solo es oficial cuando está en `Docs/` (GDD o registro de decisiones ADR).
- No propongas código de Unity para integrarlo directamente. Si propones algo técnico, hazlo como especificación; Claude Code decide la implementación.
- No reintroduzcas elementos que ya se han eliminado (ver sección 5).

---

## 2. VISIÓN DEL JUEGO (DECIDIDO)

- **Nombre**: SOMETHING WAITS / ALGO TE ESPERA
- **Tagline**: "You taught it how to find you."
- **Género**: terror psicológico, supervivencia y exploración cooperativa.
- **Perspectiva**: primera persona. **Motor**: Unity 6 + URP + C#. **Plataforma inicial**: PC (Steam).
- **Jugadores**: 1–6 por partida. **Duración**: 20–40 minutos.
- **Bucle**: preparación → entrada → exploración → objetivos → eventos y amenazas → adaptación de las criaturas → recuperación de información/objetos → activación de la extracción → escape o fracaso.
- **Pilar diferenciador**: criaturas que aprenden de los comportamientos **observables** de los jugadores mediante reglas, estados, memoria y decisiones controladas. **No** es IA generativa.

Principio de diseño clave derivado del análisis:
> **Una adaptación que el jugador no nota no existe.** Cada estrategia adaptativa necesita señales visibles en el mundo (arañazos junto al generador reparado varias veces, polvo que cae del techo, huellas en la ruta habitual). Sin ellas, el aprendizaje se percibe como azar o como trampa.

### Reglas fundamentales de las criaturas
1. Solo aprenden de lo que realmente han percibido.
2. No conocen posiciones ocultas de jugadores ni información interna que no hayan percibido.
3. Memoria limitada y con deterioro.
4. No se adaptan instantáneamente.
5. Comportamientos variados.
6. Pueden equivocarse (la memoria tiene niveles de confianza).
7. La adaptación no debe castigar injustamente a los jugadores habilidosos.
8. **Nueva**: las criaturas **no perciben pings, frases rápidas ni chat de texto** (son interfaz, no existen en el mundo). Sí perciben señales físicas: luz, bengalas, ruido, objetos lanzados.

---

## 3. DECISIONES TÉCNICAS PROPUESTAS POR CLAUDE CODE

- **Multijugador**: Netcode for GameObjects con modelo **host autoritativo** (servidor de escucha, sin servidores dedicados). El host ejecuta la criatura, el director, los objetivos y valida habilidades, enfriamientos y recursos. Los clientes solo reciben estado replicado.
- **El multijugador se construye desde la Fase 1**, no al final. Jugar en solitario = ser host con un jugador.
- **Sesiones**: Unity Transport en desarrollo; Steamworks (lobbies, invitaciones, P2P) en la fase de vertical slice.
- **Sin chat de voz integrado** (decidido por el equipo). Comunicación mediante pings contextuales, frases rápidas y chat de texto, con alcance limitado por "señal". Los jugadores pueden usar Discord por fuera; el juego ni lo necesita ni lo castiga.
- **Pantalla dividida**: pospuesta hasta después del MVP (NGO asume un jugador por conexión y la pantalla dividida debilita el terror). Se diseña la entrada y la cámara para no cerrarle la puerta.
- **Móvil**: fuera del plan. Consolas: como mucho después del lanzamiento en PC.
- **Arquitectura de código**: módulos con Assembly Definitions; la lógica (memoria, análisis, presión, composición de partidas) en C# puro, testeable y determinista con semilla; la presentación en componentes de Unity. Datos de balance en ScriptableObjects.
- **Git + GitHub + Git LFS**. Cada escena tiene un único responsable; escenas aditivas por mapa para reducir conflictos.

---

## 4. SISTEMAS DE DISEÑO

### 4.1 Arquitectura de la criatura (flujo de información)
Percepción (solo lo percibido pasa: cortafuegos anti-trampas) → Registro de eventos observados → Memoria (calor por zona + contadores con olvido) → Analizador de tendencias → Selector de estrategias (utilidad ponderada + aleatoriedad + enfriamientos + probabilidad de error) → Máquina de estados jerárquica → Navegación / animación / audio.

### 4.2 Director de encuentros
- Conoce el estado global, pero **solo regula la intensidad**: concede o veta encuentros, impone calma. **Nunca le da posiciones de jugadores a una criatura.**
- **Índice de presión 0–100**: factores ponderados, suavizado temporal, tope de subida por minuto, fases obligatorias de recuperación. La caída de un jugador **reduce** temporalmente la presión, nunca la aumenta.
- **Tokens**: un único token de **persecución** activa y un token de **emboscada** con enfriamiento global. Dos criaturas no persiguen a la vez.

### 4.3 Dificultad dinámica (decidida)
- Capa 1: escalado por número de jugadores (1–6). No solo vida/velocidad: también encuentros, objetivos, recursos, presión y oportunidades. Con más jugadores, el diseño reparte al equipo (objetivos simultáneos en zonas distintas, menos luz por persona) para que el terror no se diluya.
- Capa 2: adaptación durante la partida mediante el índice de presión.

### 4.4 Roles (sistema híbrido, decidido)
Los roles dan ventajas, no exclusividad. Ningún rol es obligatorio.
- **Técnico** (único): reparación rápida temporal; repara más rápido; menos inventario. Puede sellar rejillas de conductos.
- **Médico** (único): estabilizar rápido a un compañero; más eficiencia con objetos médicos; menos almacenamiento.
- **Investigador** (único): analizar rastros de las criaturas; detecta anomalías; algunas herramientas hacen ruido. Propuesta: identifica qué criatura hay en la partida y localiza nidos.
- **Explorador** (único): desplazamiento silencioso temporal; recupera resistencia más rápido; menos carga.
- **Comunicador** (repetible): **REQUIERE REDISEÑO** porque ya no hay chat de voz. Propuesta de Claude: amplía el alcance de pings y señal, sus pings marcan amenazas detectadas y puede desplegar un repetidor.
- **Logística** (repetible): punto temporal de suministros; carga objetos pesados con menos penalización; pierde velocidad si carga demasiado.
- Repetir roles no debe producir efectos acumulativos abusivos.

### 4.5 Las 4 criaturas de la v1.0 (propuestas, pendientes de validar)
Todas comparten un núcleo ("Creature Kit": percepción con sensores Vista/Oído/Rastro/Vibración, memoria, analizador, cerebro, navegación multicapa, habilidades, estímulos y presentación en red) y cada una añade su comportamiento propio.

| | **Rastreador** | **Observador** | **Residente** | **Trepador** |
|---|---|---|---|---|
| Fantasía | Depredador que no suelta el rastro | Algo te mira desde la oscuridad | Esta zona es suya | "Estaba encima de ti todo el tiempo" |
| Distancia | Media → corta | Larga | Variable (según territorio) | Muy corta |
| Presión | Persecución sostenida | Exposición acumulada | Control del espacio | Sobresalto y paranoia vertical |
| Sentido clave | Rastro | Vista | Vibración en su territorio | Vibración + vista hacia abajo |
| Mecánica | Los jugadores dejan rastros que se desvanecen | Estar en su campo visual acumula exposición; al llenarse ataca | Reclama zonas, cierra puertas, corta la luz, crea nidos | Se mueve por paredes, techos y conductos; emboscadas en caída |
| Aprende | Rutas repetidas → intercepta | Zonas de permanencia → elige miradores | Zonas de reparación → las fortifica | Zonas de detención → coloca nidos encima |
| Debilidad | Agua/químicos borran rastros; puertas lo frenan | Luz intensa, bengalas, romper la línea de visión | Débil fuera de su territorio; restaurar energía le quita zonas | Luz directa la aturde; no anida en zonas iluminadas; sensores de movimiento/térmicos la revelan; vulnerable en el suelo |
| Contrajuego | Separarse, variar rutas | Cobertura, vigilar en parejas | Recuperar zonas por orden | Mirar arriba, cubrir el techo del compañero, iluminar zonas de detención, sellar rejillas |

**Detalle del Trepador** (la más nueva):
- Habilidades: desplazamiento vertical por estructuras visibles (vigas, tuberías, bandejas de cables); tránsito por conductos (tarda y suena: aviso); emboscada en caída que **derriba, no mata**; repliegue obligatorio tras atacar. Candidata a evaluar: "arrastre" de un jugador aislado hacia una rejilla (puede frustrar).
- Reglas de justicia: la emboscada siempre tiene aviso previo (polvo, goteo, chasquidos, sombra en la linterna) con duración superior a la latencia de red; no embosca dos veces seguidas al mismo jugador; el director concede cada emboscada.
- Requisito de dirección de arte: **los techos deben tener detalle y siluetas legibles**.

Orden de implementación previsto: **Rastreador → Observador → Trepador → Residente** (cada una añade un solo sistema nuevo; el Trepador va antes que el Residente para resolver pronto su riesgo técnico).

### 4.6 Compatibilidad entre criaturas
- Máximo **2 criaturas simultáneas** en la v1 (una sola en solitario y dificultad baja). Pendiente de confirmar.
- Etiquetas: Rastreador `pursuit, tracking, ground` · Observador `stalker, long-range, light-weak` · Residente `territorial, environment, power-control` · Trepador `ambush, vertical, close-range, light-averse`.
- Rastreador + cualquiera: permitida (con Trepador, el director nunca concede persecución y emboscada sobre la misma zona).
- Observador + Residente: permitida.
- Observador + Trepador: desaconsejada (ninguna persigue y ambas se contrarrestan con luz). Peso bajo.
- Residente + Trepador: condicional (cortar la luz potencia demasiado al Trepador). Solo dificultad alta y con tope de zonas oscuras.
- Cada criatura aprende solo de lo que ella percibe; **no comparten memoria**.

### 4.7 Mapas de la v1.0 (mínimo 3)
1. **Hospital abandonado** — extracción propuesta: ambulancia en el garaje (energía + llave).
2. **Laboratorio subterráneo** — extracción: ascensor de carga (reinicio + espera).
3. **Estación de investigación forestal** — extracción: helicóptero (torre de radio + bengala + aguantar la espera).

Cada mapa: distribución propia, objetivos específicos, eventos, rutas alternativas, zonas de peligro, identidad visual y sonora, condiciones de extracción.

- **Grafo de zonas**: cada mapa se divide en zonas conectadas. Es el lenguaje espacial común para la memoria, las rutas aprendidas, el territorio del Residente, el director y la colocación de objetivos/eventos.
- **Variación controlada, no generación procedural**: mapas hechos a mano con puntos de variación por semilla (puertas abiertas/bloqueadas, energía inicial, objetivos y objetos, pasillos derrumbados, clima y hora en la estación forestal).
- **Capacidades de mapa**: PowerGrid, DoorNetwork, ClimbCoverage, DuctNetwork, LongSightlines, OutdoorRatio. Cada criatura declara requisitos mínimos.

Afinidad prevista (a validar):

| | Hospital | Laboratorio | Estación forestal |
|---|---|---|---|
| Rastreador | Alta | Alta | Muy alta |
| Observador | Media | Baja | Muy alta |
| Residente | Muy alta | Alta | Media |
| Trepador | Alta | Muy alta | Baja (solo interiores, salvo que se diseñe escalada en árboles) |

### 4.8 Composición de partida ("Run Composer")
Determinista con semilla, ejecutado en el servidor: presupuesto de amenaza (según jugadores y dificultad) → filtro por requisitos del mapa → sorteo ponderado por afinidad → reglas de compatibilidad → objetivos → variantes del mapa → mazo de eventos → extracción.
Fuentes de rejugabilidad: selección de criaturas, combinaciones controladas, objetivos variables, eventos aleatorios, variantes del escenario, extracciones distintas, adaptación de las criaturas y dificultad dinámica.

---

## 5. ELEMENTOS ELIMINADOS (NO REINTRODUCIR)
- **El Imitador** y todas sus dependencias.
- Imitación de voces de compañeros, voces falsas, conversaciones falsas, manipulación del chat de voz, engaños basados en audio vocal.
- ~~Chat de voz integrado como dependencia del diseño.~~ **[SUSTITUIDO 2026-12-10: el chat de voz por proximidad está aprobado (C-01). No eliminarlo.]**
- Sensor "electrónico" y aprendizaje basado en "uso de radio".

---

## 6. ALCANCE POR NIVELES

| | Prototipo | v1.0 comercial | Después del lanzamiento |
|---|---|---|---|
| Criaturas | Rastreador | Rastreador, Observador, Trepador, Residente | Nuevas criaturas |
| Mapas | 1 mapa de prueba greybox (base del Laboratorio) | Hospital, Laboratorio, Estación forestal | Pueblo, Fábrica, Mina |
| Jugadores | 1–4 online (host) | 1–6 online + Steam | Pantalla dividida, consolas |
| Roles | Ninguno o 1 de prueba | 6 roles | Nuevos roles o variantes |
| Adaptación | 1–2 estrategias | Estrategias propias por criatura | Memoria entre partidas (pendiente) |
| Comunicación | Pings básicos | Pings contextuales, frases rápidas, texto, alcance por señal | — |
| Composición | Run Composer basado en datos con 1 entrada | Máx. 2 criaturas con compatibilidad | Modos especiales |

Hito clave: **prueba de reutilización** — la segunda criatura (Observador) debe poder añadirse sin modificar el núcleo compartido. Si no es posible, se corrige la arquitectura antes de producir más contenido.

---

## 7. FASES DE DESARROLLO (reorganizadas)
0. **Fundación**: Git + LFS, proyecto Unity, paquetes, estructura, documentación, compilación y tests en modo batch.
1. **Prototipo en red**: controlador FPS en red, interacción, inventario básico, linterna, ruido, zonas y rastros, mapa greybox.
2. **Criatura v1 (Rastreador)** + prueba técnica de 2–3 días de la red de escalada del Trepador.
3. **Bucle de partida**: objetivos, extracción, victoria/derrota, derribo/reanimación, Run Composer, telemetría básica. → **Hito M1: partida completa 1–4 jugadores**.
4. **Memoria y adaptación** + **Observador** (prueba de reutilización) + herramientas de depuración visual.
5. **Roles y dificultad** por número de jugadores.
6. **Steam, comunicaciones (pings/texto) y pulido de terror** → **Hito M2: playtest cerrado**.
7. **Contenido**: Trepador, Residente, Hospital, Estación forestal y Laboratorio final (fase más larga).
8. **Optimización y QA**: perfilado, red con latencia simulada, simulaciones de balance criaturas × mapas × jugadores.
9. **Lanzamiento**: builds, página de Steam, posible Early Access.

---

## 8. RIESGOS IDENTIFICADOS
1. **Alcance**: 4 criaturas + 3 mapas + 6 roles + 6 jugadores para un equipo pequeño. El coste de contenido (rigs, 15–25 animaciones por criatura, audio, mapas con arte e iluminación) domina el proyecto.
2. **Adaptación imperceptible o injusta**: se mitiga con señales visibles, depuración visual y pruebas tempranas.
3. **Explosión de combinaciones de balance**: requiere telemetría y simulaciones.
4. **Distinguir criaturas**: cada una necesita una firma sonora inconfundible para que el contrajuego funcione.
5. **Terror diluido con 6 jugadores**.
6. **Trepador**: mayor riesgo técnico (movimiento vertical) y mayor coste de animación.
7. **Emboscadas que se sientan baratas**: reglas de aviso previo y gestión del director.
8. **Coste de CPU del host** con 2 criaturas y 6 jugadores.
9. **Coherencia de modelos generados por IA**: estilo visual definido y checklist de importación.

---

## 9. DECISIONES PENDIENTES
**Técnicas / de producción**
1. Versión de Unity: ¿6000.6.2f1 (instalada) o la LTS vigente?
2. Repositorio: ¿GitHub privado con LFS?
3. ¿Quién produce el arte? ¿Trabaja el responsable solo?
4. Hardware objetivo (GPU de referencia) y estilo visual.
5. Presupuesto (cuota de Steam Direct, assets de pago).

**De diseño**
6. ¿Máximo de 2 criaturas simultáneas?
7. ¿Los jugadores saben qué criatura les espera o identificarla es parte del juego (vía Investigador)?
8. ¿Las criaturas matan o derriban? ¿Se decide por criatura?
9. Reglas de muerte: derribo → reanimación → muerte con espectador; ¿sin reaparición dentro de la partida?
10. ¿La memoria de las criaturas persiste entre partidas?
11. Rediseño del **Comunicador** sin voz.
12. ¿"Arrastre" del Trepador como candidato o descartado?
13. Trepador en la Estación forestal: ¿solo interiores o escalada en árboles?
14. Residente + Trepador: ¿solo dificultad alta o prohibidos juntos?
15. ¿El mapa de prueba se convierte después en el Laboratorio definitivo?

**De red (añadidas tras la auditoría técnica de Codex)**
16. Si el host se desconecta: ¿la partida termina de forma controlada y se vuelve al lobby? (Recomendación de Claude Code: sí en la v1.0; migración de host evaluada después del lanzamiento.)
17. ¿Se impide entrar a una partida ya empezada en la v1.0? (Recomendación de Claude Code: sí, solo se entra desde el lobby.)

Nota de la auditoría: Multiplayer Play Mode solo simula hasta 4 jugadores por instancia; las pruebas de 5–6 jugadores requieren builds independientes.

---

## 10. LO QUE TE PIDO

1. **Audita** todo lo anterior como director de diseño: señala incoherencias, riesgos de diseño que no se hayan visto y decisiones que debilitan la experiencia de terror.
2. **Da una recomendación razonada para cada decisión de diseño pendiente (puntos 6–15)**. Para las técnicas (1–5), solo señala implicaciones de diseño; las resuelve el responsable del proyecto con Claude Code.
3. **Propón el rediseño del Comunicador** sin chat de voz, coherente con la regla de que las criaturas no perciben la interfaz.
4. **Valida o corrige el diseño de las 4 criaturas**, en especial el Trepador. Para cada una: 3 estrategias adaptativas concretas con sus señales visibles en el mundo.
5. **Propón la estructura del GDD** (índice con secciones) que guardaremos en `Docs/GDD.md`.
6. **Propón 5–10 casos de prueba de diseño** para el prototipo (Rastreador + mapa greybox) que permitan saber si la adaptación se percibe y es justa.

Formato de respuesta:
- Responde en español, con secciones numeradas que correspondan a los puntos 1–6.
- Marca cada propuesta como **[RECOMENDADO]**, **[OPCIONAL]** o **[DESCARTAR]**.
- Distingue siempre entre prototipo, v1.0 y post-lanzamiento.
- No escribas código. No reintroduzcas elementos de la sección 5.
- Termina con una lista breve de **decisiones que necesitas que confirme el responsable del proyecto**.
