# Encargo 013 — Antigravity: escáner, muestra 07, parejas de criaturas y rendimiento

SOMETHING WAITS (Unity 6000.6.2f1, URP, C#, NGO, host autoritativo). Responde siempre en español.
Carpeta: `C:\Proyectos\SOMETHING-WAITS-IDEAS`. Rama: `gemini/ideas-009`.

Cinco partes: arreglar el escáner de Dirección, dar utilidad al vial mientras lo llevas, contar mejor su historia, evitar que se repitan las parejas de criaturas y mejorar el rendimiento. Hazlas en orden, con un commit local por parte. Al acabar, entrega el informe y PARA.

## PASO 0
1. `git status` y `git log --oneline -1`. Claude ya dejó la rama al día con lo último. Si no existe `World/Extraction/EscapeActor.cs`, para y avisa.
2. No guardes en ningún commit los materiales de `Art/Materials` ni `UniversalRenderPipelineGlobalSettings.asset`: Unity los ensucia solo.

## REGLAS
1. Lee `AGENTS.md` y `Docs/DECISIONS.md` (sobre todo D-07, D-16, D-18, D-20 y D-22).
2. Trabaja solo en tu carpeta. No abras ni cambies `SOMETHING-WAITS-GEMINI`.
3. No toques `Creatures/**` (salvo `CreatureSpawner.cs` y `CreatureRoster.cs` en la parte 4, y lo que la parte 5 demuestre con medidas, sin cambiar cómo se comportan), `WallResidentBuilder.cs`, la cámara y los tiempos de `EscapeCamera`, ni `Docs/DECISIONS.md`. Lo que haya que apuntar en decisiones va en el informe.
4. El cliente solicita; el host valida y aplica. Todos ven lo mismo, también quien se reconecta.
5. El vial sigue siendo **un solo objeto obligatorio**, en la nevera y con el mismo rol, identificador y reparto. No cambia ningún otro objeto ni las etapas de la misión.
6. Valores en ScriptableObject. Lógica pura separada de MonoBehaviour. Sin paquetes, voces ni recursos externos. Modelos y sonidos por código; los sonidos nuevos, en `Docs/AUDIO_SOURCES.md`.
7. Regenerar solo con `PrototypeAssetBuilder.BuildLabOnly` y **justo después** `WallResidentBuilder.Build`. Nunca `BuildAll`.
8. Cambios mínimos. Commits por nombre de archivo. Sin push, rebase, reset, clean, checkout de archivos ni stash. No cierres un Unity que no hayas abierto tú.

---

# PARTE 1 — El escáner está encima de un cadáver

**Qué se ve:** del mueble del escáner salen dos piernas y un brazo, con el charco de sangre debajo.

**Causa, ya comprobada:** `BuildDirector` (`PrototypeAssetBuilder.Upper.cs`) sienta un cadáver con `H.Seated` en `U(28.6, 9.82)`, contra la pared. Ese cuerpo no tiene colisionador. `BuildScanner` (`PrototypeAssetBuilder.Containers.cs`) busca hueco con `FindFurnitureSpot`, que solo ve colisionadores: cree que el sitio está libre y lo pone en (28.3, 4, 9.5), a 44 cm.

**Arreglo:**
1. Cadáver y escáner separados, con sitio para usarlo de pie. Mejor el escáner bien puesto en la pared y el cuerpo a su lado, a un metro o más, como si hubiera muerto intentando llegar.
2. El charco y la salpicadura van con el cuerpo, no con el escáner. El escáner no tapa los dibujos de la pared, las notas, las puertas ni la salida de emergencia.
3. Que no se repita: el buscador de sitio tiene que conocer los cuerpos del decorado (`H.Seated`, `H.Sprawled`). Usa zonas reservadas del constructor. **No les añadas colisionadores al juego**, porque cambiarían el paso de jugadores y criaturas. Los demás muebles no deben moverse: compara sus posiciones antes y después.
4. **Aviso engañoso:** con el vial en otro hueco del inventario, el escáner sigue diciendo «Requiere: Vial de muestra», aunque pulsar E funciona. Si lo llevas en cualquier hueco debe decir «Analizar la muestra». El aviso se calcula para el jugador local con su propio inventario. Arréglalo solo en el escáner y di en el informe en qué otros sitios pasa igual.
5. La cinemática final empieza mirando al escáner (`ScannerAnchor`): comprueba que ese plano sigue bien.

---

# PARTE 2 — Para qué sirve el vial

Hoy se coge, se mete y ya está. Ahora **la muestra está viva y reacciona a lo que hay cerca**, y eso obliga a decidir: conservarla como aviso o entregarla y avanzar.

**En la mano: detector**
- Con el vial **en la mano**, el líquido reacciona a la criatura más cercana, también a través de paredes, techos y conductos:
  - lejos: quieto, verde apagado;
  - media: burbujea despacio y brilla algo más;
  - cerca: se agita, se oscurece y tintinea contra el cristal.
- Distancias iniciales para «media» y «cerca»: Fácil 18 y 9 m, Normal 15 y 7, Difícil 12 y 6, Pesadilla 9 y 5.
- **No dice dónde está, cuál es ni cuántas hay.** Ni flechas, ni números, ni texto. La reacción es igual con las seis.
- Tarda 1–2 s en cambiar y tiene margen para no parpadear en el límite.
- Es poco fiable a propósito: cuenta en línea recta, así que reacciona igual si está en el piso de arriba.
- El precio: ocupa la mano y, al analizarlo, lo pierdes. Guardado en el inventario no avisa.
- El tintineo y el brillo no son estímulos para las criaturas. Con «Reducir parpadeos» el brillo cambia despacio. Con subtítulos activos, «Tintineo de cristal», solo para quien pueda oírlo.
- El host calcula el nivel (0, 1 o 2) y replica solo ese nivel, nunca la distancia. Los compañeros lo ven en la mano de quien lo lleva. Los espectadores no reciben información extra (D-16).
- Mira antes `ThreatSense` y `HeldItemVisuals`: el latido y el silencio que ya existen se quedan igual.

**En el escáner: análisis**
- Al meterlo empieza un análisis de **12 s**: zumbido, luz que recorre el tubo y barra en la pantalla. No hace falta quedarse.
- Hace ruido al empezar y al terminar, como estímulos normales del host y con la fuerza en el ScriptableObject. Que atraiga, pero que no sea una condena.
- Solo al terminar cuenta como analizado y da paso al ascensor. No se cancela ni se pierde si quien lo puso muere, se aleja o se desconecta. Quien se reconecta ve el análisis por donde va.
- Se puede analizar antes de encender los generadores, como ahora.
- `IsScanned`, `IsLocked` y la energía deben seguir siendo coherentes con `LabMission`. Si el objetivo ya es analizar la muestra, durante esos 12 s dice «Espera a que termine el análisis».
- Pantalla: ámbar en espera, barra durante el análisis y verde al terminar.

---

# PARTE 3 — La historia de la muestra 07

**Idea central:** la muestra salió del **Sujeto 07**, el de la hoja clínica del Quirófano («Hora 5: abre los ojos»). El director quitó el fusible para que nada saliera. El ascensor no se abre sin analizarla porque es su último filtro: comprueba **qué está a punto de salir**.

1. **Etiqueta** del vial, legible al tenerlo en la mano: «MUESTRA 07 · NO AGITAR» y, a mano, «no está muerta».
2. **Nota nueva en Muestras**, cerca de la nevera pero sin decir dónde está el vial. Cuenta que el líquido se movía cuando algo pasaba por el pasillo y que acabaron llevándolo encima para saber cuándo callarse. **Enseña a usar el detector sin explicarlo como un tutorial.**
3. **Nota junto al cadáver** de Dirección. Era quien llevaba la muestra. Quiso analizarla antes de irse y no llegó. Explica por qué el ascensor la exige.
4. **Resultado en la pantalla** al terminar, y se puede volver a leer con E:

   > MUESTRA 07 · ANÁLISIS COMPLETO
   > Tejido: humano.
   > Estado: vivo.
   > Coincidencias en el edificio: {jugadores que siguen en la partida + 1}
   > Salida autorizada.

   El número se fija en el host al terminar. No lo expliques en ningún sitio: el jugador tiene que darse cuenta de que sobra uno.
5. **Informe final** (`NetworkIncidentReport`): una línea con quién analizó la muestra.

Las notas nuevas siguen el tono de las que hay en `PrototypeAssetBuilder.Notes.cs`: cortas, de alguien que trabajaba allí, con una pista cierta. Ninguna nombra a la criatura de la partida ni da la posición de un objeto (D-07). No contradigas la nota «Último informe del director».

---

# PARTE 4 — Las parejas de criaturas se repiten

**Qué nota el usuario:** jugando al azar con un amigo salen casi siempre las mismas: The Guest con The Ram, o con The Watcher. Se aprenden y la partida se hace más fácil.

**Lo que ya comprobó Claude:** los seis pesos de `CreatureRoster.asset` valen 1 y no hay semilla fija. Simulando 300 000 sorteos con el mismo algoritmo, las 14 parejas permitidas salen parecido (6,6–7,5 % cada una). El sorteo es justo, pero **no recuerda las partidas anteriores**, así que puede repetir varias veces seguidas.

**Qué hacer:**
1. Antes de cambiar nada, descarta otra causa: que «Al azar» no esté activo de verdad. `MatchSetup.chosen` es estático y conserva entre partidas lo que se marcó en el menú. Juega varias partidas seguidas sin cerrar el juego, volviendo al menú, y comprueba que lo que se ve marcado es lo que se usa.
2. **Memoria de partidas** en el equipo del anfitrión, guardada aunque se cierre el juego:
   - la misma pareja no vuelve a salir hasta que pasen al menos 5 partidas de dos criaturas;
   - una criatura de la última partida tiene mucha menos probabilidad en la siguiente (peso inicial ×0,25), y las que llevan más tiempo sin salir, algo más;
   - nunca las mismas dos criaturas dos partidas seguidas, ni siquiera una sola repetida tres veces seguidas;
   - con una sola criatura (Fácil, Normal o en solitario) se aplica la misma idea.
3. Se apunta la partida cuando se eligen las criaturas, aunque luego se abandone. No cuentan las elegidas a mano, Pesadilla, `ForcedId` ni las pruebas.
4. Siguen valiendo los pesos del asset, D-06 y D-14 (The Dweller y The Crawler no van juntas). Si las reglas dejan sin opciones, se relaja primero la memoria, nunca D-14.
5. La lógica, pura y con semilla, separada de donde se guarda. Los números, en un ScriptableObject.
6. **No se enseña a los jugadores** qué salió ni qué puede salir (D-07). Los clientes no reciben el historial.

---

# PARTE 5 — Rendimiento

**Qué nota el usuario:** en algunas zonas parece que el juego está cargando y los FPS caen mucho. En una captura suya en Dirección, dentro del editor y con los paneles F2 y F3 abiertos, marcaba 38 FPS. Su equipo es una RTX 3060 con un i5-10400F.

Son **dos problemas distintos**: FPS bajos de forma continua y tirones al entrar en una zona. Mídelos por separado. **No optimices nada sin haberlo medido.**

**1. Medir primero**
- `PerformanceTests` solo mide 5 sitios y ninguno es nuevo. La última medida guardada es del 14 de diciembre, de antes de Muelle, Bioterio, Sótano y del Dweller en la pared. Entonces daba unos 110 FPS, con 8–11 millones de triángulos por fotograma.
- Añade Dirección, Muestras, Criogenia, Quirófano, Muelle, Bioterio y Sótano inundado, con y sin luz, con dos criaturas cerca y con las seis de Pesadilla.
- Añade un **recorrido** a velocidad de correr que pase por todas las zonas y apunte cada fotograma de más de 33 ms: dónde fue y qué lo causó. Hazlo dos veces seguidas: lo que solo pasa en la primera es carga o preparación.
- Mide a 1920×1080, sin VSync y sin límite, en calidad Alta y Baja. Necesita ventana y tarjeta gráfica: en batch no vale. Usa el Profiler y Frame Debugger. Que el usuario no esté jugando a la vez.
- Guarda la tabla de **antes** en el informe.

**2. Dónde mirar** (sospechas; confírmalas o descártalas con datos)
- La escena no tiene **ningún LOD** ni **oclusión calculada**, y solo 264 de 2355 objetos están marcados como estáticos: puede estar dibujando salas que no se ven. `m_GPUResidentDrawerEnableOcclusionCullingInCameras` está apagado en `PC_RPAsset`.
- Hay salas enteras metidas en una sola malla (`Alta_Direccion`, por ejemplo): se dibujan completas aunque solo se vea una esquina, también en las sombras. `Lab.asset` ocupa 324 MB.
- 255 luces, 61 de ellas con sombras. `LampShadows` solo reparte las lámparas de tipo foco: mira qué pasa con las demás, la linterna y las de las zonas nuevas.
- Sombras suaves en calidad alta y copia de la imagen (`RequireOpaqueTexture`): comprueba si alguien la usa.
- 47 sistemas de partículas y 296 fuentes de sonido: ¿siguen trabajando lejos del jugador?
- `WaterRippleZone` busca en toda la escena todos los jugadores y criaturas cada pocas décimas mientras el Sótano está inundado, estés donde estés. Además, crea y destruye un objeto por onda.
- Tirones de la primera vez: sombreadores que se preparan al ver un material nuevo, sonidos y texturas que se generan por código al usarse, mallas que se suben a la tarjeta y la creación de las criaturas. `CreatureSoundWarmup` ya reparte los sonidos de las criaturas: amplía esa idea.
- Memoria creada por fotograma y pausas del recolector: `OnGUI`, HUD, `FindObjects…`, textos.

**3. Arreglar**, de lo que más gana a lo que menos, con una medida después de cada cambio
- Lo que se pueda preparar, se prepara durante la carga o la cinemática de entrada, no al llegar a la sala. La carga no debe alargarse más de 3 s.
- **El juego se tiene que ver igual.** No bajes la calidad de Alta, no quites decorado, luces ni niebla, y no cambies la oscuridad. Si una mejora se nota a la vista, no la apliques: propónla en el informe con imágenes.
- No cambies el movimiento, los sentidos ni las decisiones de las criaturas, los colisionadores, la navegación ni la red.
- Si divides mallas o activas oclusión, revisa que no aparezcan ni desaparezcan cosas al girar, abrir puertas, mirar por cristales, rejillas y escondites, ni en las cinemáticas o al observar a un compañero.
- Sin paquetes nuevos.

**4. Meta en el equipo del usuario, en calidad Alta y dentro del editor sin paneles de depuración:** 60 FPS o más en todas las zonas con dos criaturas, y ningún tirón de más de 50 ms al entrar en una sala por segunda vez (100 ms la primera). Si algo no llega, dilo con su número y su causa. No maquilles la medida.

---

# PRUEBAS
- **EditMode:** nivel según distancia y dificultad, margen y retardo; tiempo del análisis; texto y número del resultado. Una prueba que falle si un mueble o el escáner invade un cuerpo del decorado.
- **EditMode, parejas:** en 10 000 partidas seguidas salen las 14 parejas con frecuencia parecida, nunca se incumple el punto 2 de la parte 4 ni D-14; el historial se guarda y se lee, y uno dañado o vacío no rompe nada.
- **PlayMode:** el vial avisa en la mano y no en el inventario; no avisa después de entregarlo; el ascensor no responde a mitad del análisis y sí al final; quien lo puso se desconecta y termina igual; alguien entra a mitad y lo ve bien; aviso correcto con el vial en otro hueco.
- Actualiza `ContainerTests` y `LabMissionTests`, que esperan que el análisis sea inmediato, sin quitarles comprobaciones.
- Pasa EditMode completo y, en PlayMode, `ContainerTests|LabMissionTests|EscapeTests|HeldItemTests|InventoryTests|UpperFloorTests|WallResidentTests|CreatureTests|PerformanceTests|BasementTests|SoundTests`. Como la parte 5 puede tocar cualquier zona, pasa PlayMode completo una vez al final. Tres pruebas `TheBlowIsQuickButFair` ya fallaban: no las toques.
- **Capturas**, y míralas tú: el escáner y el cadáver desde la puerta y de cerca, los tres niveles del vial en primera persona, la pantalla en sus tres estados, las notas y el primer plano de la cinemática final.

# INFORME
`Docs/handoff/REPORT_ANTIGRAVITY_013.md`: qué cambiaste, archivos, valores elegidos, resultados de las pruebas, **tabla de rendimiento antes y después por zona y calidad** con lo que ganó cada cambio, qué sospechas eran falsas, qué falta probar con dos jugadores reales, qué apuntar en `DECISIONS.md` y dudas para el usuario.
