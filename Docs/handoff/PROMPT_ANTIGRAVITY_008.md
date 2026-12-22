# Encargo 008 — Antigravity: contenedor, mejoras, Bioterio y Sótano

Trabajas en SOMETHING WAITS (Unity 6000.6.2f1, URP, C#, NGO, host autoritativo).
Carpeta: C:\Proyectos\SOMETHING-WAITS-GEMINI. Rama: gemini/pruebas (incluye el commit 3c24dcc o uno posterior).
Responde siempre en español.

## ANTES DE EMPEZAR
Lee AGENTS.md, Docs/DECISIONS.md (sobre todo D-19, D-20 y D-21) y Docs/PROPUESTA_MAPA_6_JUGADORES.md.
Si Docs/DECISIONS.md o este archivo salen sin commit en git, es correcto: no los toques.

## ORDEN DE TRABAJO
Parte 1: contenedor. Parte 2: mejoras. Parte 3: Bioterio (3A plano, 3B construir). Parte 4: Sótano (4A plano, 4B construir).
Cada parte se hace en una conversación nueva. El usuario te dice en el chat cuál toca: haz SOLO esa, entrega el informe y PARA. Lee las reglas, tu parte, PRUEBAS e INFORME; no hace falta que leas las demás.

## REGLAS
- El mapa se genera por código en Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.*.cs. No edites a mano Lab_01.unity, prefabs ni mallas: cambia el constructor y regenera.
- Regenera SOLO el laboratorio: PrototypeAssetBuilder.BuildLabOnly (menú «SOMETHING WAITS/Prototipo/Regenerar solo el laboratorio»). No uses BuildAll.
- Al regenerar pueden cambiar materiales de Art/Materials/Lab/*.mat que no has tocado. Dímelo en el informe; no los descartes con git.
- Los tests necesitan Unity cerrado. Si está abierto, pídeme que lo cierre; no lo cierres tú.
- El cliente solicita; el host valida y aplica. Las criaturas solo usan lo que perciben.
- Balance en ScriptableObjects. Lógica pura separada de MonoBehaviour, con tests. Sin paquetes nuevos.
- No toques: chat de voz, embestidas, comportamiento del Cabrío, La Paciente, reparto por dificultad, pistolas de dardos, ConnectionMenu.cs ni Docs/DECISIONS.md.
- Nada de criaturas nuevas, voces falsas ni sustos a pantalla completa nuevos.
- No hagas commit, push, reset, clean, checkout ni stash. Claude revisa y une.
- No relajes ni borres un test para que pase. No digas que algo funciona si no lo has probado.
- Si el mismo error sigue tras dos intentos distintos, para y explícalo.

## PARTE 1: poder entrar en el contenedor de carga
Está en DockDressing(), PrototypeAssetBuilder.Dock.cs: x 53,5…59,5, centro z 17,4, 2,4 m de ancho y 2,6 m de alto, abierto al oeste.
Causa: tras las cajas hay un m.Collider(...) que ocupa todo el interior (línea 208). Las paredes ya tienen su propia colisión porque usan m.Solid.
1. Quita ese bloque.
2. Dale colisión propia al suelo, al techo y a las dos puertas abiertas. Hoy son m.Box, que solo se ven.
3. El suelo queda a 0,1 m: pon una rampa corta en la entrada para que ni jugadores ni criaturas tropiecen (la navegación sube como mucho 0,12 m).
4. Las cuatro cajas van en zigzag y cierran el paso. Agrúpalas al fondo y deja al menos 3,5 m de largo libres y 1,2 m de ancho. El jugador mide 1,8 m de alto y 0,35 m de radio; las criaturas usan 0,36 m de radio.
5. Dale un motivo para entrar: un punto donde pueda salir un objeto y algún detalle de terror (arañazos por dentro, una manta, una nota breve). No lo conviertas en un escondite.
6. Las criaturas también deben poder entrar y salir: no puede ser un refugio seguro.
7. Revisa el resto del Muelle por si hay más colisiones invisibles que ocupen huecos donde parece que se cabe. Lista lo que encuentres y corrige solo lo claro.
Tests en DockTests.cs: el jugador cabe y llega al fondo, y hay camino de navegación completo desde la nave hasta dentro y de vuelta.

## PARTE 2: mejorar el Muelle y lo que se ve al jugar
De noche y con la linterna encendida, casi todo es negro.
1. Mantén el miedo, pero que se lea el espacio: refuerza un poco la luz de luna de las claraboyas y las luces de emergencia para distinguir siluetas, paredes y salidas. No lo ilumines entero ni cambies la duración o el alcance de la linterna.
2. Las motas de polvo del haz se ven como puntos blancos grandes y brillantes. Hazlas más pequeñas, tenues y suaves, sobre todo cerca de la cámara.
3. La barra de objetos casi no se ve: sube el contraste de los huecos, del número y del seleccionado, sin hacerla más grande.
4. El interior del contenedor y las cajas se ven planos: añade óxido, chapa ondulada, marcas de carga y suelo de madera gastada, con el estilo y los materiales del proyecto.
5. Aparte: Armario_Almacen, en el Almacén (3, 0, -10), se cruza con los rastros de sangre del decorado. Sepáralos.
Entrega capturas de antes y después desde el mismo punto.

## PARTE 3: BIOTERIO (ala norte, planta baja)
Es donde se criaban los animales de prueba.

### 3A. PLANO, SIN PROGRAMAR
Entrégame medidas y coordenadas, salas, entradas, recorridos en bucle y lista de archivos que tocarás. Espera mi visto bueno.

Sitio:
- Unos 1.500 m² al norte del laboratorio. Orientativo: x -14…36, z 32…62, a la altura 0.
- El muro norte de Criogenia está en z = 26 (x -20…-12) y el del Invernadero en z = 24 (x 16…30).
- El ascensor de extracción sale por el muro norte en x = 11, z = 26. Mide su cabina y rodéala: no la tapes ni la muevas.
- Comprueba también que no choca con la planta alta ni con el decorado de la cinemática final.

Tres entradas (aprobadas), unidas al ala por pasillos cortos:
1. Desde Criogenia, por su muro norte.
2. Desde el Invernadero, por su muro norte.
3. Desde el Muelle, por su muro norte (z = 22, con x mayor de 45). Siempre abierta y sin cerradura. Evita el contenedor de carga y Caja_Muelle_Norte.
MUY IMPORTANTE: Criogenia y el Invernadero están cerrados a propósito. Nadie puede colarse en ellos por el Bioterio sin su tarjeta o herramienta. La entrada 2 pide el destornillador, como el Invernadero. Para la entrada 1, mira cómo se accede hoy a Criogenia (tarjeta roja y palanca) y propón la cerradura que respete esa progresión. Las criaturas siguen las mismas reglas de puertas que en el resto del mapa.

Salas, todas con dos salidas:
1. Recepción de animales: básculas, jaulas de transporte y registros. Sala de llegada, algo más tranquila.
2. Galería de jaulas: el corazón del ala. Filas de jaulas que forman pasillos, unas cerradas, otras reventadas desde dentro.
3. Corrales: espacio amplio con vallas, paja y comederos. Se ve a través de los barrotes, así que también te ven.
4. Cámara frigorífica: canales colgadas que tapan la vista, vaho y luz azulada.
5. Quirófano veterinario: mesa grande con correas, focos y material.
6. Sala de lavado: baldosas, desagües, mangueras y vapor.
7. Cuarto del cuidador: pequeño, con notas que cuenten qué pasó.

Terror:
- Jaulas vacías con el nombre del animal; la última lleva el nombre de una persona.
- Marcas de cascos y cuernos en las paredes. Es el origen del Cabrío: que se intuya antes de verlo, sin decirlo.
- Las canales de la cámara se balancean cuando pasa cerca un jugador o una criatura real, nunca solas.
- Respiraciones y golpes metálicos lejanos como ambiente. No cuentan como ruido para las criaturas ni imitan voces humanas.
- Sin animales vivos.

Juego:
- Las puertas de las jaulas chirrían al abrirse o cerrarse y ese ruido lo oyen las criaturas. Abrirlas despacio hace menos ruido si el sistema de puertas actual ya lo permite.
- Algunas jaulas sirven de escondite con las reglas de D-21. No crees otro sistema de escondites ni cambies los porcentajes. Que no haya tantos como para que el ala sea segura.
- Cebo: un dispensador de pienso fijo en los corrales. Al accionarlo hace ruido unos segundos y atrae criaturas hacia allí. Tiene un tiempo de espera entre usos. Lo valida el host y usa el sistema de ruido actual. Sus valores van en un ScriptableObject. No añadas un objeto nuevo al inventario.
- Reparte pilas, contenedores y puntos de objetos con las reglas actuales, sin cambiar cuántos objetos obligatorios hay.
- Añade puntos de ronda para las criaturas. No le des al Cabrío preferencia por el ala: su relación con ella es solo decorado.

### 3B. CONSTRUIR (solo tras mi visto bueno)
Crea PrototypeAssetBuilder.Vivarium.cs siguiendo el estilo de Dock.cs. Ten en cuenta:
- La navegación llega ahora solo hasta z = 31 (límites en PrototypeAssetBuilder.Creature.cs): amplíala.
- Marca como no pisable todo lo que quede por encima de la cabeza, como se hace en el Muelle.
- Añade las zonas en PrototypeAssetBuilder.Scatter.cs con acceso libre, porque se llega por la entrada 3.
- El plano de la planta baja solo llega hasta z = 30: amplíalo en Tools/generate-textures.py y ajusta la escala y el centro en PrototypeAssetBuilder.Plans.cs para que el punto rojo siga bien colocado.
- Añade carteles hacia las tres entradas.
- Comparte mallas y materiales entre jaulas: son muchas. Pocas luces con sombra. Si no hay nadie cerca, el ala no debe gastar rendimiento; usa la técnica que ya haya y explica cuál.
Tests nuevos (VivariumTests.cs):
- Se entra y se sale por las tres entradas con lo que pide cada una.
- Sin tarjeta ni herramienta NO se llega a Criogenia ni al Invernadero desde el Bioterio.
- Las criaturas llegan a todas las salas y vuelven; no hay salas sin salida.
- Todos los objetos se alcanzan y la misión siempre se puede completar.
- La puerta de jaula y el dispensador hacen ruido que oyen las criaturas; el dispensador respeta su espera y se ve igual en host y cliente.

## PARTE 4: SÓTANO INUNDADO (planta -1)

### 4A. PLANO, SIN PROGRAMAR
Entrégame un plano con medidas y coordenadas, las salas, las dos entradas, los recorridos en bucle y la lista de archivos que tocarás. Espera mi visto bueno.

Sitio y entradas:
- Suelo a y = -4, bajo el laboratorio actual, unos 1.800 m². Techo bajo con tuberías, pero siempre con paso libre para un jugador de pie, salvo desvíos cortos para ir agachado.
- Dos entradas: escalera desde la Sala de bombas (x 16…30, z -14…-1) y escotilla desde Dormitorios (x -20…-6, z -15…-6). Bajo la escotilla pon una escalera estrecha que se pueda andar, no una de mano: jugadores y criaturas deben poder usar las dos entradas. Siempre abiertas, también en solitario.
- La función Stairs() ocupa 5,7 × 9,7 m: comprueba si cabe en Bombas; si no, haz una más pequeña.

Salas, todas con dos salidas:
1. Sala de achique: tres bombas enormes y el panel que vacía el agua.
2. Galería de tuberías: larga, estrecha, con vapor y goteo.
3. Cisterna: sala grande con columnas, reflejos y eco. El sitio más inquietante.
4. Cuadros eléctricos: seca y elevada, con chispas y zumbido.
5. Archivo hundido: estanterías caídas, cajas flotando y notas que cuenten qué pasó.
6. Taller de mantenimiento: seco, con objetos y escondites.

Terror:
- Ondas en el agua que delatan que algo se ha movido cerca, siempre causadas por un jugador o criatura real.
- Goteos y golpes de tubería lejanos como ambiente. No cuentan como ruido para las criaturas.
- Oscuridad casi total, con pocas luces de emergencia rojas y sus reflejos.

Juego:
- Agua hasta los tobillos (unos 0,15 m) en parte del suelo, con caminos secos más largos: se elige entre rápido y ruidoso o lento y silencioso.
- Andar por el agua hace más ruido y correr, mucho más; agachado, poco. Usa PlayerNoiseEmitter y FootstepClassifier; no crees otro sistema de ruido.
- Las criaturas también suenan al pisar agua, para poder oírlas venir.
- El panel de achique vacía el agua en unos 40 s. Mientras funciona hace un ruido fuerte que atrae criaturas. Después el suelo queda seco. El host manda y todos ven el mismo nivel. Tiempos y volúmenes, en un ScriptableObject.
- Vaciarlo es opcional: nunca puede impedir terminar la misión.
- El agua no mata, no ahoga y no frena.
- Reparte escondites, pilas y puntos de objetos con las reglas actuales, sin cambiar cuántos objetos obligatorios hay.
- El Trepador debería aprovechar las tuberías del techo si el sistema de escalada actual lo permite sin reescribirlo. Si no, dímelo.

### 4B. CONSTRUIR (solo tras mi visto bueno)
Crea PrototypeAssetBuilder.Basement.cs siguiendo el estilo de Dock.cs. Ten en cuenta:
- Hay que abrir huecos reales en la losa de la planta baja; no basta con esconderla.
- La navegación llega ahora solo hasta y = -1 (PrototypeAssetBuilder.Creature.cs): amplíala hacia abajo sin perder lo ampliado para el Bioterio.
- PrototypeAssetBuilder.Scatter.cs solo conoce las plantas 0 y 1 (FloorIndex = floor > 1 ? 1 : 0), y LabMission cuenta como planta baja todo índice <= 0. Añade la planta -1 y revisa los textos.
- Varios tests y AutoplayBot suponen que la altura es 0 o 4. Adáptalos sin perder lo que comprueban.
- Añade el plano del sótano y los carteles hacia las dos entradas.
- Si no hay nadie cerca, no debe gastar rendimiento en luces ni dibujado, igual que el Bioterio.
Tests nuevos (BasementTests.cs): se entra y se sale por las dos escaleras; las criaturas llegan y vuelven; no hay salas sin salida; todos los objetos se alcanzan; el ruido cambia según andes por agua o por suelo seco; el nivel del agua se sincroniza entre host y cliente; la misión se completa sin tocar las bombas.

## PRUEBAS
- En cada parte con código: Tools\run-editmode-tests.ps1 completo. Ahora pasan 346.
- PlayMode, solo lo afectado, con: Tools\run-editmode-tests.ps1 -Platform PlayMode -Filter "NombreDelTest"
  · Parte 1: DockTests.
  · Parte 2: DockTests, FlashlightTests y PerformanceTests.
  · Parte 3B: VivariumTests, LabMissionTests, DockTests, CreatureTests, CreatureDoorTests, ContainerTests, HidingTests, EscapeTests, NotesAndWorkshopTests y PerformanceTests.
  · Parte 4B: BasementTests, VivariumTests, LabMissionTests, UpperFloorTests, CreatureTests, ClimberTests, ContainerTests, HidingTests, NotesAndWorkshopTests y PerformanceTests.
- Las 3 pruebas TheBlowIsQuickButFair ya fallaban antes: no las arregles ni las cuentes como tuyas.
- No generes el .exe ni juegues partidas completas: eso lo pruebo yo.

## INFORME AL TERMINAR CADA PARTE
1. Archivos cambiados y para qué.
2. Resultado real de los tests, con números.
3. Qué no has podido comprobar.
4. Qué debo probar yo en partida, paso a paso.
5. Dudas o decisiones que me tocan.
