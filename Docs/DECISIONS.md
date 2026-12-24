# Registro de decisiones — SOMETHING WAITS

> **Fuente única de verdad.** Si una decisión no aparece aquí como **Aprobada**, no es definitiva.
> Las decisiones técnicas de arquitectura tienen además su ADR en [`decisions/`](decisions/).
> Última actualización: 2026-12-23.

Estados: **Aprobada** · **Pendiente** · **Propuesta** (recomendación técnica aún no confirmada) · **Rechazada** · **Sustituida**

---

## A. Decisiones de diseño del handoff 001 (revisión cerrada)

Resultado al cerrar el handoff 001: **9 aprobadas · 1 pendiente** (D-11).
Actualización del handoff 002: la **orientación** de D-11 queda aprobada; sus habilidades, valores y limitaciones siguen **pendientes**.
Numeración tomada de [`handoff/PROMPT_CHATGPT_001.md`](handoff/PROMPT_CHATGPT_001.md) §9.

| ID | Decisión | Estado | Detalle |
|---|---|---|---|
| D-06 | Máximo de criaturas simultáneas | **Aprobada** | Máximo **2 criaturas simultáneas** en v1.0. En solitario y en dificultades bajas, **una sola** criatura. **Excepción (usuario, 2026-12-15):** en la dificultad **Pesadilla** salen las **seis** a la vez, también en solitario. |
| D-07 | Identidad de la criatura | **Aprobada** | Al empezar la partida la identidad es **desconocida**. El **Investigador** puede identificarla reuniendo evidencias (ver D-17). |
| D-08 | Derribos o muertes | **Aprobada** | **Derribos antes que muertes.** El prototipo se centra inicialmente en derribo y reanimación. |
| D-18 | Segunda oportunidad en solitario | **Aprobada** (usuario, 2026-12-12) | Sin compañeros que reanimen, el jugador **se levanta solo una vez por partida**. El siguiente derribo termina la partida. Los tiempos son parámetros de prototipo. |
| D-09 | Reglas de muerte | **Aprobada** | **Muerte definitiva sin reaparición** en v1.0. El jugador eliminado accede a un **modo espectador**, sujeto a reglas de información que no favorezcan a los supervivientes (ver D-16). |
| D-10 | Memoria entre partidas | **Aprobada** | **Sin memoria entre partidas** en v1.0. Cada partida comienza con la memoria de las criaturas reiniciada; el aprendizaje ocurre durante la partida. |
| D-11 | Rol Comunicador | **Aprobada (orientación)** · detalles **Pendientes** | Orientación aprobada: **coordinación del equipo**. Se considerarán repetidores, señales de emergencia y gestión de comunicaciones. **Pendiente:** habilidades definitivas, valores y limitaciones. Ver [`design/ROLES.md`](design/ROLES.md). |
| D-12 | "Arrastre" del Trepador | **Aprobada** | **Descartado.** No se implementa en v1.0. |
| D-13 | Trepador en el mapa forestal | **Aprobada** | **Limitado a interiores.** Sin escalada en árboles inicialmente; usa estructuras diseñadas para su navegación vertical. |
| D-14 | Residente + Trepador | **Aprobada** | **Combinación prohibida** en la selección de criaturas de v1.0. Puede reconsiderarse tras pruebas de balance. **Excepción (usuario, 2026-12-15):** en **Pesadilla** salen juntos, porque salen todas. |
| D-15 | Greybox del laboratorio | **Aprobada** | El greybox del laboratorio es la **base del mapa definitivo**: se reutiliza su distribución como punto de partida. El greybox **no** es el mapa comercial terminado. |
| D-19 | Ampliación del laboratorio para 6 jugadores | **Aprobada** (usuario, 2026-12-17) | Tres alas nuevas: **Muelle de carga** (este), **Bioterio** (norte) y **Sótano inundado** (planta −1), cada una con dos entradas; el **Bioterio** tiene además una **tercera, libre, desde el Muelle** (usuario, 2026-12-21), sin que se pueda entrar por él a Criogenia o al Invernadero saltándose sus cerraduras. Unos 8.400 m² en total. **Todo el mapa está abierto siempre, también con un solo jugador**: no se cierran alas según el número de jugadores. Orden: Muelle → Bioterio → Sótano, con prueba del usuario entre fases. Pendiente: una criatura más con 5–6 jugadores. Ver [`PROPUESTA_MAPA_6_JUGADORES.md`](PROPUESTA_MAPA_6_JUGADORES.md). |
| D-20 | Más objetos, tarjetas de colores y contenedores que se abren | **Aprobada** (usuario, 2026-12-17) e **implementada** el mismo día (sin commit; falta la prueba del usuario en partida) | Nuevas tarjetas **azul, verde y amarilla** con puertas y contenedores de su color. **Contenedores** que se abren (taquillas, cajones, archivadores, nichos, armarios, nevera, cuadros eléctricos, jaula, contenedor de carga, caja fuerte): unos libres y otros con tarjeta o herramienta; abrir hace ruido. Objetos nuevos: **cizalla, manivela con persiana, segundo fusible, vial con escáner en Dirección, nota con código para la caja fuerte**. Pasan de 6 a unos 12 objetos obligatorios. Por dificultad (en `MissionLayoutConfig`, editable): Fácil 1 fusible y sin amarilla; Normal 2 fusibles y amarilla; Difícil y Pesadilla, además, la tarjeta negra en la caja fuerte (era la propuesta «pendiente de confirmar»; se implementó así al pedir «implementa todo»). La amarilla abre los cuadros eléctricos. Incluye las cinemáticas inicial (unos 24 s) y final del ascensor (30 s). Ver [`PROPUESTA_OBJETOS_Y_CONTENEDORES.md`](PROPUESTA_OBJETOS_Y_CONTENEDORES.md). |
| D-21 | Escondites: riesgo sin certeza | **Aprobada** (usuario, 2026-12-21) e **implementada** ese día (sin commit; falta la prueba del usuario en partida) | Solo te sacan seguro si **te ven entrar** o **ven luz dentro**. Las demás pistas (ruido al entrar, perderte cerca, escondite repetido) hacen que vayan a revisar, y entonces hay una tirada: **15 % Fácil, 25 % Normal, 35 % Difícil, 50 % Pesadilla**; +10 puntos si repites escondite, y lo olvidan con el tiempo. El Rastreador revisa 1 por búsqueda (2 en Difícil y Pesadilla) con ese mismo tope. Huésped y Cabrío, sin pistas, no encuentran. |
| D-22 | Residente dentro de la pared | **Aprobada** (usuario, 2026-12-21) y con una **primera versión en `gemini/pruebas`** ese día (falta la prueba del usuario) | El Residente deja de andar por los pasillos: vive en las paredes de su zona, se nota como un bulto y ataca sacando medio cuerpo. Aspecto nuevo, más terrorífico. No arrastra, no usa conductos ni cierra puertas a distancia. Parte del modelo actual. Cara tapada por la piel que **se rasga y muestra el ojo** cuando te encuentra. **Pendiente:** ajustar los valores en pruebas y el modelo definitivo de hormigón. Ver [`design/RESIDENTE_V2.md`](design/RESIDENTE_V2.md). |
| D-24 | Bengala, jeringa y cuña | **Aprobada** (usuario, 2026-12-22); **implementada** ese día en local (falta la prueba del usuario en partida) | Tres objetos de un solo uso, nunca obligatorios; siguen siendo 4 huecos. **Bengala:** arde 30 s, se puede lanzar y es luz de verdad para las criaturas. **Jeringa de adrenalina:** levanta en 1 s a un compañero derribado; no sirve para uno mismo ni revive muertos (D-09, D-18). **Cuña:** la criatura tarda 5 s más en forzar una puerta de bisagra; cualquiera la quita y nunca encierra a nadie. Cantidades iniciales y detalle en `handoff/PROMPT_ANTIGRAVITY_011.md`. |
| D-25 | Seis protagonistas en 3D | **Aprobada** (usuario, 2026-12-22) · **integrada** el 2026-12-22, falta que la pruebe | Técnico (hombre), Médico (mujer), Investigador (hombre), Explorador (hombre), Comunicador (mujer) y Logística (hombre), modelados en Blender. **Sustituyen** a Elena, Valeria, Mateo, Damián, Tomás y Héctor (encargo 012, cancelado), cuyos archivos se conservan íntegros como respaldo. Al principio solo estéticos; desde el 2026-12-23 cada uno lleva su rol ([`design/ROLES.md`](design/ROLES.md)). Caras visibles y distintas; desde el 2026-12-23, con parpadeo y mirada. Se conserva el color de jugador, discreto. La estética del nivel manda. Controlador, animaciones y red, intactos. Nombres (2026-12-22, a petición del usuario; elegidos por Claude entre los del 012, pendientes de su visto bueno): Tomás (Técnico), Elena (Médica), Héctor (Investigador), Damián (Explorador), Valeria (Comunicadora) y Mateo (Logística). Diseños aprobados por el usuario e integrados en `Player.prefab`; detalles y lo que falta por medir en `CHARACTER_3D_PIPELINE.md` §14. |

## B. Reglas de audio y comunicación (confirmadas por el usuario)

| ID | Regla | Estado |
|---|---|---|
| C-01 | El juego **tendrá chat de voz por proximidad**, disponible para **todos** los jugadores. | **Aprobada** |
| C-02 | El chat de voz **no** es una herramienta exclusiva del Comunicador. | **Aprobada** |
| C-03 | Ninguna criatura imita voces humanas, reproduce voces falsas de compañeros ni se hace pasar por un jugador. | **Aprobada** |
| C-04 | Los pings de interfaz **no** son estímulos perceptibles por las criaturas. | **Aprobada** |
| C-05 | Los sonidos físicos de los jugadores **sí** pueden ser percibidos si están dentro del alcance de los sensores de la criatura. | **Aprobada** (se mantiene) |
| C-06 | Las criaturas **no** pueden escuchar el chat de voz por proximidad. La propuesta "las criaturas oyen la voz de los jugadores" queda **Rechazada**. | **Aprobada** (handoff 002) |
| C-07 | **Frases rápidas** predefinidas como alternativa al micrófono (p. ej. «Ven aquí», «Necesito ayuda», «Encontré algo», «No hagas ruido», «Estoy perdido», «Reagrupémonos»). **No** reproducen voces humanas. Diseño técnico y restricciones **pendientes**. | **Aprobada** (handoff 002) |

Reglas completas: [`GDD.md` §8](GDD.md#8-audio-y-comunicación) y [`design/AUDIO_COMMUNICATION.md`](design/AUDIO_COMMUNICATION.md).

## B2. Espectadores e Investigador (handoff 002)

| ID | Decisión | Estado | Pendiente |
|---|---|---|---|
| D-16 | **Espectadores:** no pueden comunicarse con jugadores vivos ni transmitir información desconocida para los supervivientes. | **Aprobada** | Alcance exacto de lo que puede observar un espectador. |
| D-17 | **Investigador:** identificar una criatura requiere **dos evidencias independientes**. | **Aprobada** | Evidencias definitivas, condiciones de aparición y herramientas. |

## C. Decisiones técnicas y de producción

| ID | Decisión | Estado | ADR |
|---|---|---|---|
| T-01 | Unity **6000.6.2f1**, mientras los paquetes necesarios sean compatibles. No actualizar sin razón técnica justificada. | **Aprobada** | [ADR-0001](decisions/ADR-0001-unity-version.md) |
| T-02 | Repositorio **GitHub privado con Git LFS**. `main` protegida; otros agentes trabajan en ramas independientes. Creado: `LuisAlbertoXicaliDiaz/SOMETHING-WAITS`. La protección técnica de ramas requiere GitHub Pro; mientras tanto se aplica por proceso. | **Aprobada** | [ADR-0002](decisions/ADR-0002-repositorio-git.md) |
| T-03 | Netcode for GameObjects con **host autoritativo**; multijugador desde la Fase 1. | **Aprobada** (base del plan aceptado) | [ADR-0003](decisions/ADR-0003-netcode-host-autoritativo.md) |
| T-16 | Si el host abandona o pierde conexión, **la partida termina y todos vuelven al lobby**. Sin migración de host en v1.0. | **Aprobada** | [ADR-0004](decisions/ADR-0004-desconexion-host.md) |
| T-17 | **Sin incorporación tardía** en v1.0: solo se entra mientras la sesión está en el lobby. | **Aprobada** | [ADR-0005](decisions/ADR-0005-sin-incorporacion-tardia.md) |
| T-21 | **Reconexión:** ventana de **60 segundos** para que un jugador que se cae vuelva a su partida. Se buscará recuperar personaje, rol e inventario **si el host sigue activo**. Sin migración de host en v1.0. Detalles técnicos de recuperación **pendientes**. | **Aprobada** | [ADR-0005](decisions/ADR-0005-sin-incorporacion-tardia.md) |
| T-18 | Chat de voz por proximidad: **proveedor técnico** (Vivox, Steam Voice, Dissonance u otro). | **Pendiente** | [ADR-0006](decisions/ADR-0006-chat-de-voz-proximidad.md) |
| T-19 | Navegación multicapa + **Red de Escalada** para el Trepador (en lugar de NavMesh en paredes y techos). | **Propuesta** (validar con prueba técnica) | [ADR-0008](decisions/ADR-0008-navegacion-multicapa.md) |
| T-20 | **Modelo de luz jugable** en servidor (`LightService`). | **Propuesta** | [ADR-0009](decisions/ADR-0009-light-service.md) |
| T-22 | **Movimiento del jugador con autoridad del propietario** (`NetworkTransform` Owner) y **validación de velocidad en el host**, con corrección a la última posición válida. Incluye la **inclinación de la mirada** (Hito 4), para que los demás vean hacia dónde apunta la cabeza y la linterna. Interacciones, objetos, linterna y misión siguen siendo autoritativos del host. | **Propuesta** (Fase 1, pendiente de aprobación) | [PHASE1_PROTOTYPE.md](PHASE1_PROTOTYPE.md) |
| P-03 | ¿Quién produce el arte? | **Pendiente** en parte | Personajes: Blender y FBX (D-25). Falta quién modela. |
| P-04 | Hardware objetivo (GPU de referencia) y estilo visual. | **Pendiente** en parte | Referencia: RTX 5050 Laptop de 75 W; debe ir bien en equipos modestos. Objetivo inicial: 60 FPS a 1080p con seis jugadores visibles; el mínimo no se da por validado hasta medirlo. Personajes: manda la estética del nivel (D-25). |
| P-05 | Presupuesto (Steam Direct, assets de pago, servicio de voz). | **Pendiente** | — |

## D. Contenido

| ID | Decisión | Estado | ADR |
|---|---|---|---|
| K-01 | **Imitador eliminado**. Criaturas de v1.0: Rastreador, Observador, Residente, Trepador y El Huésped. | **Aprobada** | [ADR-0007](decisions/ADR-0007-criaturas-v1.md) |
| K-02 | Mínimo **3 mapas** en v1.0: Hospital, Laboratorio subterráneo, Estación forestal. | **Aprobada** | — |
| K-03 | Sistema de roles **híbrido** (ventajas, no exclusividad). | **Aprobada** | — |
| K-04 | **Dificultad dinámica** en dos capas (número de jugadores + adaptación en partida). | **Aprobada** | — |
| K-05 | Orden de implementación de criaturas: Rastreador → Observador → Trepador → Residente. | **Propuesta** | — |

---

## E. Pendientes abiertos

| Tema | Qué falta | Origen |
|---|---|---|
| Comunicador | Visto bueno a la llamada de posición y sus valores (primera versión, 2026-12-23) | D-11 |
| Espectadores | Alcance exacto de observación | D-16 |
| Investigador | Visto bueno a las huellas como evidencia (primera versión, 2026-12-23) y si habrá otras | D-17 |
| Frases rápidas | Diseño técnico y restricciones | C-07 |
| Reconexión | Detalles técnicos de recuperación | T-21 |
| Voz | Proveedor técnico | T-18 |
| Producción | Arte; hardware objetivo y estilo visual; presupuesto | P-03, P-04, P-05 |

## F. Historial de cambios del registro

| Fecha | Cambio |
|---|---|
| 2026-12-10 | Creación del registro. Cierre de la revisión del handoff 001 (9 aprobadas, 1 pendiente). |
| 2026-12-10 | **Sustituida** la propuesta anterior "sin chat de voz integrado; comunicación solo por pings y texto" → ahora **chat de voz por proximidad aprobado** (C-01). Se mantiene la prohibición de imitación de voces. |
| 2026-12-10 | **Sustituida** la propuesta anterior "Residente + Trepador condicional en dificultad alta" → ahora **prohibida** (D-14). |
| 2026-12-10 | **Sustituida** la propuesta anterior "Arrastre como candidato" → ahora **descartado** (D-12). |
| 2026-12-10 | Handoff 002: **Rechazada** la propuesta "las criaturas escuchan el chat de voz" (registrada como C-06). Aprobadas C-07 (frases rápidas), D-16 (espectadores), D-17 (Investigador), T-21 (reconexión 60 s) y la orientación de D-11 (Comunicador). C-05 se mantiene sin cambios. |
| 2026-12-12 | Aprobada por el usuario D-18 (segunda oportunidad en solitario). |
| 2026-12-15 | Aprobado por el usuario el modo **Pesadilla** (las seis criaturas a máxima dificultad) como excepción a D-06 y D-14 solo en ese modo. |
| 2026-12-12 | K-01 ampliada por el usuario: **El Huésped** se queda como quinta criatura. Quiere una sexta, **sin elegir todavía**. |
| 2026-12-21 | D-19 ampliada por el usuario: tercera entrada al Bioterio, desde el Muelle y siempre abierta. |
| 2026-12-21 | Aprobada por el usuario D-21 (escondites). Sustituye el encuentro seguro por pistas y el tope del 65 % del Rastreador. |
| 2026-12-21 | Confirmado por el usuario (cambios que pidió directamente a Antigravity): la **cizalla** de D-20 pasa a llamarse **«Pinzas»** en el juego; **cinco puertas interiores con cadena** (tres en el Bioterio y dos en el Sótano) que se cortan con ellas, sin cerrar ningún ala entera (D-19); el **panel de achique** está en una jaula encadenada y pide además el destornillador, y vaciar el Sótano sigue siendo opcional; el **Residente se aleja** tras golpear (D-08); menú principal con música y efectos nuevos. |
| 2026-12-21 | Aprobada por el usuario D-22 (Residente dentro de la pared y rediseño), con su ficha completa. |
| 2026-12-22 | Aprobada por el usuario D-24 (bengala, jeringa y cuña). D-23 queda reservada para la propuesta del encargo 010, sin aprobar. |
| 2026-12-22 | Encargada por el usuario la mejora de la **cinemática final** (fase 3 del encargo 011) e implementada en local: pasa de 30 a **34 s**, la criatura que ataca es **la de la partida** (una de las seis, con su animación real) y termina con una silueta en una **ventana roja**. Pendiente de que el usuario diga si la silueta cruza (ahora) o se queda quieta. |
| 2026-12-22 | Encargadas por el usuario e implementadas en local (encargo 013, partes 1–4): el **escáner** de Dirección se separa del cadáver; la **muestra 07** en la mano reacciona a la criatura más cercana (3 niveles; Fácil 18/9 m, Normal 15/7, Difícil 12/6, Pesadilla 9/5), sin decir cuál ni dónde; el **análisis tarda 12 s** y hace ruido; notas, etiqueta, resultado en pantalla e informe final; el anfitrión **recuerda las criaturas de partidas al azar** (misma pareja no antes de 5 partidas de dos). D-06 y D-14 no cambian. Falta la prueba del usuario. |
| 2026-12-22 | Aprobada por el usuario la lista de seis protagonistas (D-25). Sustituye a los seis personajes del encargo 012, que queda cancelado. |
| 2026-12-22 | D-25 ampliada por el usuario: personajes solo estéticos, caras visibles, color de jugador discreto, Blender y FBX, y archivos del encargo 012 conservados. P-03 y P-04, respondidas en parte. |
| 2026-12-22 | Etapa 1 de D-25 autorizada y ejecutada en escena aparte; resultados en `CHARACTER_3D_PIPELINE.md` §13, a la espera de aprobación. Respaldo del encargo 012 en la rama local `respaldo/encargo-012`, sin subir. |
| 2026-12-22 | Pedido por el usuario: el **escáner** de Dirección debe atraer a las criaturas y sonar propio. Ahora hace ruido al empezar (alcance 27 m), chirría cada 2,5 s (35 m) y al terminar (38 m); las paredes lo reducen. Antes eran dos ruidos de 15 y 17 m. Sonidos nuevos de centrifugadora. No cambia ninguna criatura: el Cabrío sigue atendiendo solo a ruidos fuertes mientras come y el Residente no sale de su pared. |
| 2026-12-22 | El usuario entrega una imagen de referencia por personaje. Guardadas en `ArtSource/Characters/<Nombre>/Referencias/`. Hay diferencias con las descripciones, sobre todo en el Explorador; nada modelado todavía. |
| 2026-12-22 | El usuario aprueba los seis modelos («me gustaron») y pide añadirlos al juego. Integrados: se eligen en el menú, sustituyen al técnico y la técnica, cuyas mallas y código se conservan. Controlador, animador, manos, red y `EscapeActor`, sin cambios. |
| 2026-12-23 | Encargado por el usuario e implementado en local: **animaciones y gestos** de los seis personajes, animados en Blender (andar, correr, agacharse, de lado, caer, reanimar, usar, batería; postura propia, doce gestos en reposo, parpadeo y mirada), **pelo** de la Médica y la Comunicadora rehecho y **linterna en el espejo** corregida. Cambia el punto de D-25 «sin animación facial al principio» y el de no tocar el animador; red, cámara y `EscapeActor`, sin cambios. Unida también en local la optimización del encargo 013 (parte 5). Falta su prueba en partida. |
| 2026-12-23 | El usuario encarga rehacer modelos, agarre, animaciones, espejo y FPS, y autoriza descargar **MPFB/MakeHuman** (programa GPL 3 fuera del juego; recursos CC0). Hecho en local solo con la **Médica**, a la espera de su visto bueno; los otros cinco no cambian hasta entonces. Agarre propio por objeto en primera persona. Sin cambios en red, cámara ni `EscapeActor`. Detalle en `CHARACTER_3D_PIPELINE.md` §15. |
| 2026-12-23 | El usuario **rechaza la Médica realista** (MPFB): prefiere el cuerpo, las proporciones, la cara y el pelo de la anterior. Vuelve la anterior con más volumen delante y detrás y una melena nueva que cae también por delante; la cara no se toca. Se conservan el agarre por objeto, el movimiento, el espejo, la linterna y los FPS. El canal realista no se usa en ningún personaje. Falta su visto bueno. |
| 2026-12-23 | El usuario pide **manos más naturales** (con imágenes de referencia), agarre propio de cada objeto, codo y muñeca naturales y **uñas de color** en la Médica y la Comunicadora. Hecho en local en los seis: la mano sale de la malla CC0 de MPFB/MakeHuman; cuerpos y caras no usan el canal realista. Detalle en `CHARACTER_3D_PIPELINE.md` §16. Falta su visto bueno. |
| 2026-12-23 | El usuario **aprueba el rediseño de las seis criaturas** («los diseños están perfectos») y pide pasarlo al juego con buenas animaciones. Rastreador con ojos vacíos, blancos y brillantes; Residente más aterrador, con la cabeza que se abre por la grieta; Cabrío más demoníaco, con sus ojos ámbar y sin símbolo en el pecho. Cambian aspecto y movimiento; no cambian comportamiento, red, colisión, navegación ni sonido. Hecho en local, falta su prueba. Detalle en `CREATURE_3D_PIPELINE.md`. |
| 2026-12-23 | Pedido por el usuario tras probarlo: **sustos con más movimiento** (tres embestidas, cambios de lado y manos que agarran la vista, propios de cada criatura; misma duración), la **cara completa del Residente** en el suyo, el **brazo libre más pegado** al cuerpo y el **objeto de la mano izquierda más adelante** visto desde fuera. Implementado en local; falta su visto bueno. |
| 2026-12-23 | Encargado por el usuario («Hazlos tú») e implementado en local: **un generador posible en el Bioterio y otro en el Sótano**. Son 31 sitios, el **máximo** que admite la red: para añadir otro hay que quitar uno o cambiar cómo se envían. La partida elige primero por zona y dentro de ella el sitio, para que las zonas con uno salgan tanto como las de dos; ya no se obliga a usar las tres plantas, porque el Sótano saldría siempre. Texturas de hormigón, suelos, paredes, sangre, carteles y pantallas al doble de resolución; las cajas de palanca son de madera clavada. Los **conductos de la planta alta** esperan que apruebe el plano. |
| 2026-12-23 | Pedido por el usuario tras probarlo: **el Huésped, un poco más lento**. Persigue a 2,6–4,6 m/s (antes 2,9–5,0) y al echarse encima va a 5,2 (antes 6,2), lo mismo que corre un jugador. La dificultad lo sigue multiplicando. Implementado en local; falta que lo pruebe. |
| 2026-12-23 | Pedido por el usuario: **pantalla de derrota nueva** (el expediente del equipo, manchado, con cada ficha sellada «No regresó» y el informe en la misma hoja) y **sala previa sin personajes repetidos** antes de la esclusa: cada jugador elige ficha, el host comprueba que no haya dos iguales y da la orden de bajar. El personaje ya no se elige en el menú. D-25 no cambia: siguen siendo solo estéticos. Implementado en local; falta que lo pruebe con varios jugadores. |
| 2026-12-23 | Pedido por el usuario tras probarlo e implementado en local, falta que lo pruebe: **ojos y colmillos del Huésped** al atacar (ojos nuevos con brillo propio, sin mechones delante, y mandíbula que muerde de verdad), **nombre del jugador** elegido en la sala previa y mostrado sobre su ficha, **bombas de achique** con sonido de máquina industrial, **lanzadardos** con disparo e impacto nuevos (y uno para cuando da en algo duro, que antes no sonaba) y **escondites** con animaciones nuevas. Los compañeros **ven a quien está escondido** (rendijas reales en la taquilla, puerta y tapa entornadas); para las criaturas no cambia nada. Entrar o salir de un escondite tarda 1,15 s (antes 0,95). |
| 2026-12-23 | Pedido por el usuario e implementado en local, falta que lo pruebe: **sin linterna, The Watcher y The Stalker también atacan**. Mirar a The Watcher sin alumbrarlo solo lo detiene 3 s: después avisa, ahoga las luces y viene de frente a 2,6 m/s (andar son 3,2); una linterna o una bengala lo vuelve a parar. The Stalker ya no se conforma con mirar y marcharse si vas sin luz: se fija antes en ti, se acerca callado y salta desde la oscuridad (se le oye encogerse justo antes). Además, **un poco más de pecho** en la Médica y la Comunicadora, con la misma ropa. |
| 2026-12-23 | Pedido por el usuario e implementado en local, falta que lo pruebe: **pupilas nuevas del Huésped** (rotas, con grietas negras y sangre, cada una de un tamaño) y **aviso de qué criaturas ven la linterna** desde dentro de un escondite. Nombra a las seis, no solo a las de la partida, para no revelar cuáles hay (D-07); los subtítulos siguen sin nombrar criaturas. |
| 2026-12-23 | Pedido por el usuario e implementado en local, falta que lo pruebe: **los seis roles con su habilidad** (tabla y valores en [`design/ROLES.md`](design/ROLES.md)). **Cambia D-25**: los personajes dejan de ser solo estéticos. **Cambia la regla de roles repetibles**: Comunicador y Logística también son únicos, porque los personajes no se repiten. D-11 y D-17 tienen su primera versión; K-03 (ventajas, no exclusividad) se mantiene. |
| 2026-12-23 | Pedido por el usuario e implementado en local, falta que lo pruebe: **dos conductos largos en la planta alta** según el plano que se le enseñó. A: Depósito, Recepción y Quirófano (unos 38 m). B: Quirófano y Entreplanta, colgado sobre el Muelle (unos 23 m). Se cruzan agachado, las criaturas también caben y salen en el plano de pared. Además, **ficha con la historia y la edad** de cada personaje en la sala previa («Leer historia»), el host sale como «Listo» y los nombres ya no se mezclan entre jugadores virtuales. |
| 2026-12-23 | El usuario **aprueba el plano** del ala oeste de la planta alta («va me gusta y decoralo super bien») y se implementa en local, falta que lo pruebe: **Celdas de pacientes, Terapia, Archivo médico**, su pasillo y el **Enlace** desde Depósito. Se entra **sin llave** desde Depósito; la puerta de la Subestación pide la **tarjeta roja**, porque sin ella el ala se saltaría la cerradura de Observación. El conducto A gana un ramal al Archivo médico. Añade escondites, muebles que se registran, sitios de objetos de Tier 0 y puntos de ronda; **ningún generador** (la red ya está en su máximo de 31). El archivo tiene un corcho con las fotos de los seis protagonistas, fechado años antes: es un hilo de historia nuevo, sin visto bueno todavía. |
| 2026-12-23 | Pedido por el usuario («dales un retoque a las skins femeninas… en especial el cabello y formas») e implementado en local, falta que lo vea: **Médica** con melena más llena, raya natural y flequillo abierto que se une al resto, castaña con puntas claras; **Comunicadora** con flequillo de lado y **trenza** sobre el hombro. Talle más marcado y pernera entallada en las dos; en la Comunicadora, también algo más de cadera, y la cara: ojos algo mayores, boca cerrada con sonrisa leve, nariz y mandíbula más finas. **La cara de la Médica no se toca**: el usuario ya la eligió el 2026-12-22. |
| 2026-12-23 | Fallo corregido al ampliar la planta alta: **el Residente** tomaba como casa el punto de ronda más cercano en línea recta, aunque estuviera en otra planta, e ignoraba a quien tenía delante. Ahora prefiere siempre los de su planta (`ResidentBrain.Closest`). |
| 2026-12-23 | Pedido por el usuario («una mejor animacion al caminar e ir de lado apuntando y caminando como una persona real») e implementado en local, falta que lo pruebe: a velocidad normal los seis **caminan deprisa** en vez de trotar; **de lado y en diagonal caminan** con la cadera girada hacia donde van, cruzando los pies, en vez de abrir y cerrar las piernas; con la linterna en la mano el pecho y el brazo van más firmes. Las velocidades del juego no cambian. Corregido de paso: tras un teletransporte las piernas se quedaban atrás casi un segundo. |
