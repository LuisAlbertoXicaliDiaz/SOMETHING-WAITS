# Propuesta de mejoras — Gemini (Tarea 1: solo análisis)

- **Destinatario:** Responsable del proyecto y Claude Code
- **Rama prevista:** `gemini/pruebas` (carpeta `C:\Proyectos\SOMETHING-WAITS-GEMINI`)
- **Estado:** Abierto (pendiente de que el usuario elija qué mejora implementar primero)
- **Alcance respetado:** No se ha modificado código, ni red, ni autoridad del host, ni criaturas, ni generación de escenas, ni `Docs/DECISIONS.md`. Tampoco se propone selector de criaturas ni proveedor de voz.

---

## Aviso previo: contradicciones encontradas con la documentación

Antes de listar las mejoras, se detectó esta diferencia entre el estado actual del proyecto y los documentos oficiales:

1. **Sexta criatura («Cabrío»):** En el código ya existen seis criaturas (incluida `Assets/_Project/Code/Creatures/Goat/` y su audio en `Docs/AUDIO_SOURCES.md`), pero en `Docs/DECISIONS.md` (K-01 y nota del 2026-12-12), `Docs/GDD.md` (§4) y `Docs/decisions/ADR-0007-criaturas-v1.md` solo figuran **cinco** criaturas aprobadas y se indica que la sexta está **«sin elegir todavía»**. Además, `Docs/PHASE3_GAMEPLAY.md` solo documenta tres (Rastreador, Huésped y Observador). No se ha tocado ningún documento oficial.
2. **Texto desactualizado en el menú:** En `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs` (línea 204) el pie del menú sigue diciendo `"Prototipo · Fase 2 · de 1 a 6 jugadores"`.

---

## Las 10 mejoras propuestas (ordenadas por importancia)

### 1. Corregir fallos de navegación en Opciones con mando y mostrar cómo cambiar de pestaña
- **Área:** Menús, comodidad con mando y fallos probables.
- **Qué problema resuelve:**
  1. En el juego compilado, al bajar al ajuste **Resolución** con mando o teclado, los botones izquierda/derecha no cambian el valor. En el Editor de Unity, ese mismo fallo salta al ajuste **Sincronización vertical** y bloquea izquierda/derecha en él.
  2. Con mando se puede cambiar entre las pestañas *Gráficos*, *Sonido* y *Controles* usando `LB`/`RB` (`L1`/`R1`), pero en pantalla no aparece ningún aviso de esos botones; quien juega con mando no sabe cómo pasar a las otras pestañas.
  3. Al abrir *Opciones* desde el menú principal no se reinicia la pestaña ni el foco (a diferencia de cuando se abre desde la pausa).
  4. La lectura de navegación en `OptionsPanel.Draw` corre en cada evento de `OnGUI` (incluido `Layout`), lo que puede cambiar opciones o llamar a `Screen.SetResolution` en mitad del cálculo de diseño de la interfaz.
- **En qué me baso:**
  - **Comprobado en el código:**
    - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`, líneas 85–87 y 180–196: `row.SuppressHorizontalRepeatForNextStep()` pone `suppressHorizontalRepeat = true` en cada fotograma, y en `Step` (línea 194) hace `if (!suppressHorizontalRepeat) step = horizontal;` — eso impide cualquier cambio con izquierda/derecha en **Resolución** (en build) o en **Sincronización vertical** (en el Editor, porque `Display` vuelve en la línea 104 sin llamar a `Step`).
    - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`, líneas 29–61: se leen `Previous`/`Next` para cambiar de pestaña, pero las pestañas (líneas 54–61) no dibujan la etiqueta del botón del mando.
    - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`, líneas 36–48 y 120: la entrada horizontal/vertical se consume dentro de `OnGUI` sin restringirla a un solo pase por fotograma ni evitar `EventType.Layout`.
    - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`, líneas 167–174 frente a 504: `Go(Page.Options)` no llama a `OptionsPanel.ResetFocus()`.
  - **Solo supuesto (pendiente de probar jugando):** Que alguien usando solo mando se quede atascado en la pestaña *Gráficos* sin descubrir `LB`/`RB`.
- **Archivos que tocaría:**
  - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`
  - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`
  - (Opcional) Un test pequeño de lógica de foco/navegación en `Assets/_Project/Code/Tests/EditMode/`.
- **Dificultad:** Baja.
- **Riesgo de romper algo:** Bajo. Solo afecta a la interfaz local de opciones; no toca red, escenas ni lógica de juego.
- **Cómo lo probarías en Unity:**
  1. Conecta un mando, abre *Opciones* desde el menú principal y desde la pausa.
  2. Comprueba que junto a las pestañas aparece qué botón cambia de pestaña (`LB` / `RB` o `L1` / `R1`) y que al pulsarlos cambia limpiamente.
  3. Baja hasta *Sincronización vertical* (en el Editor) o *Resolución* (en build) y comprueba que izquierda y derecha cambian el valor sin saltos dobles.
  4. Sal de *Opciones* y vuelve a entrar desde el menú principal: debe volver al principio sin quedarse en una pestaña vieja.

---

### 2. Opción de agacharse con un toque (sin mantener) e invertir eje vertical también en ratón
- **Área:** Comodidad con mando y controles.
- **Qué problema resuelve:**
  1. Para caminar agachado (hacer menos ruido, abrir puertas despacio o cruzar el conducto), ahora mismo hay que **mantener pulsado** `B` / `○` en mando (o `C` en teclado). En un mando, mantener `B` / `○` con el pulgar derecho hace casi imposible mover a la vez la cámara con el stick derecho.
  2. La opción actual *"Invertir eje vertical del stick"* solo invierte la cámara en mando, no en ratón. Quien juega con ratón invertido no tiene forma de activarlo.
- **En qué me baso:**
  - **Comprobado en el código:**
    - `Assets/_Project/Code/Players/Input/PlayerInputReader.cs`, línea 99: `CrouchHeld = crouch != null && ... && crouch.IsPressed();` — solo admite mantener pulsado (a diferencia de correr, que ya tiene `SprintToggle` en las líneas 82–92).
    - `Assets/_Project/Settings/InputSystem_Actions.inputactions`, líneas 475–491: `Crouch` está asignado a `<Gamepad>/buttonEast` y `<Keyboard>/c`.
    - `Assets/_Project/Code/Players/PlayerPreferences.cs`, líneas 18–28 y `Assets/_Project/Code/Players/Network/PlayerMotor.cs`, líneas 122 y 277: `InvertY` solo se aplica dentro de `ProcessStickLook(...)`, nunca al movimiento del ratón.
  - **Solo supuesto:** Que la mayoría de jugadores con mando preferirán agacharse con un toque, mientras que en teclado habrá quien prefiera mantener o alternar (por eso conviene darlo como opción en *Controles*).
- **Archivos que tocaría:**
  - `Assets/_Project/Code/Players/PlayerPreferences.cs`
  - `Assets/_Project/Code/Players/Input/PlayerInputReader.cs`
  - `Assets/_Project/Code/Players/Network/PlayerMotor.cs`
  - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`
  - Pruebas unitarias en `Assets/_Project/Code/Tests/EditMode/Players/`.
- **Dificultad:** Baja.
- **Riesgo de romper algo:** Bajo. El movimiento sigue usando el mismo `PlayerInputFrame.CrouchHeld` y la validación del host (`ServerMovementGuard`) no cambia. Hay que cuidar que al correr o levantarse tras derribo/escondite el estado alternado se limpie bien.
- **Cómo lo probarías en Unity:**
  1. En *Opciones → Controles*, activa *"Agacharse con un toque"*.
  2. En partida (con mando y con teclado), pulsa una vez `B`/`○` o `C`: el personaje se queda agachado y puedes girar la cámara libremente. Pulsa de nuevo (o corre) para levantarte. Comprueba que bajo el conducto no te levanta hasta salir.
  3. Activa *"Invertir eje vertical"* y prueba a mirar arriba y abajo tanto con ratón como con mando.

---

### 3. Accesibilidad visual: opciones para reducir movimiento de cámara y destellos/parpadeos
- **Área:** Accesibilidad (temblor de cámara y destellos).
- **Qué problema resuelve:**
  - El juego tiene vaivén continuo de cámara al caminar/correr, inclinación lateral al entrar en escondites y vaivén en la cámara del menú. Esto puede causar mareo a personas sensibles.
  - También tiene parpadeos rápidos de tipo estroboscópico (entre 9 y 26 veces por segundo) en tubos averiados, luces bajo el aura de peligro y linterna con batería crítica, lo que resulta molesto o peligroso para personas sensibles a destellos.
  - Hoy no existe ninguna opción para reducir ninguno de los dos efectos.
- **En qué me baso:**
  - **Comprobado en el código:**
    - Movimiento de cámara fijo: `Assets/_Project/Code/Players/Network/PlayerMotor.cs` (líneas 204 y 254–266, método `Bob` e inclinación `roll`), `Assets/_Project/Code/World/Cameras/OverviewCamera.cs` (líneas 21–26), `Assets/_Project/Code/UI/Prototype/HidingHud.cs` (línea 23).
    - Parpadeos rápidos fijos: `Assets/_Project/Code/World/Power/FlickerLight.cs` (líneas 28–32, ruido a 22 Hz), `Assets/_Project/Code/World/Power/Dread.cs` (líneas 57, 65 y 74, ruido a 11–19 Hz), `Assets/_Project/Code/Players/Equipment/PlayerFlashlight.cs` (líneas 131–136, caída brusca al 15 % a 9 Hz).
    - Además, `Assets/_Project/Code/Creatures/Core/Runtime/CreatureJumpscare.cs` (líneas 193–196) aplica sacudida fuerte de cámara y luz parpadeante a 26 Hz. **No tocaré ese archivo por tus reglas**, pero dejaré la preferencia en `World` para que Claude pueda leerla ahí con dos líneas.
    - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs` y `PlayerPreferences.cs`: no tienen ningún ajuste de accesibilidad.
  - **Solo supuesto:** Que suavizar el parpadeo a una respiración lenta de luz (sin apagones bruscos) conserva el aviso visual de peligro y batería baja sin provocar fatiga ni fotosensibilidad.
- **Archivos que tocaría:**
  - Un pequeño contenedor de preferencias locales en `Assets/_Project/Code/World/` (por ejemplo `AccessibilityPreferences.cs`, guardado en `PlayerPrefs`, sin dependencias hacia `UI`).
  - `Assets/_Project/Code/Players/Network/PlayerMotor.cs`
  - `Assets/_Project/Code/Players/Equipment/PlayerFlashlight.cs`
  - `Assets/_Project/Code/World/Power/Dread.cs`
  - `Assets/_Project/Code/World/Power/FlickerLight.cs`
  - `Assets/_Project/Code/World/Cameras/OverviewCamera.cs`
  - `Assets/_Project/Code/UI/Prototype/HidingHud.cs`
  - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`
  - Pruebas unitarias en `Assets/_Project/Code/Tests/EditMode/`.
- **Dificultad:** Media.
- **Riesgo de romper algo:** Bajo. Todo es presentación local en el cliente; no altera la luz lógica, ni la batería, ni lo que perciben las criaturas.
- **Cómo lo probarías en Unity:**
  1. Abre *Opciones* y activa *"Reducir movimiento de cámara"* y *"Reducir destellos y parpadeos"*.
  2. Comprueba que el fondo del menú deja de balancearse y que al caminar/correr la cámara se mantiene firme.
  3. Mira un tubo averiado en el laboratorio o deja la linterna cerca de una criatura / con poca batería: en vez de parpadear rápido, la luz bajará y subirá despacio.

---

### 4. Claridad inmediata para jugadores nuevos: escondites con linterna encendida, indicador de sigilo y textos claros
- **Área:** Claridad y HUD.
- **Qué problema resuelve:**
  1. **Trampa invisible al esconderse:** Si entras a una taquilla o contenedor con la linterna encendida, el juego la deja encendida (delatándote ante criaturas como El Huésped), pero el HUD **oculta** el panel de la linterna mientras estás dentro. Un jugador nuevo cree que ya está seguro y no entiende por qué lo encontraron.
  2. **Texto equivocado en la linterna:** El HUD siempre dice `"F encender"`, aunque la linterna ya esté encendida (debería decir `"F apagar"`).
  3. **Sin indicador de postura/sigilo ni guía breve inicial:** Al empezar la partida no se recuerda qué teclas permiten correr, agacharse o encender la linterna, ni hay una señal pequeña que confirme que estás agachado (sigilo).
  4. **Mensajes poco claros al apuntar:** Una puerta con llave dice `"Puerta cerrada con llave"` incluso si llevas la llave en la mano/inventario (aunque al pulsar `E` la abre); el generador dice `"Colocar fusible"` aunque no tengas el fusible.
  5. **Pie del menú desactualizado:** Aún pone `"Prototipo · Fase 2"`.
- **En qué me baso:**
  - **Comprobado en el código:**
    - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`, líneas 292 y 299: `if (flashlight != null && flashlight.IsEquipped && !hidden) DrawFlashlight(...)` oculta el indicador de linterna al esconderse.
    - `Assets/_Project/Code/Players/Vitals/PlayerHiding.cs`, línea 9: comentario confirma que la linterna sigue encendida dentro; `PlayerFlashlight.cs`, línea 87 permite apagarla con `F`.
    - `Assets/_Project/Code/UI/Prototype/HidingHud.cs`, línea 42: solo escribe `"ESCONDIDO"`, sin recordar cómo salir ni avisar si la linterna está encendida.
    - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`, línea 431: siempre escribe `encender` sin mirar `flashlight.IsOn`.
    - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`, línea 204: `"Prototipo · Fase 2 · de 1 a 6 jugadores"`.
    - `Assets/_Project/Code/World/Interaction/NetworkDoor.cs`, línea 103 y `NetworkGenerator.cs`, línea 101: prompts fijos sin distinguir si el jugador local tiene ya la llave o el fusible (la UI puede mostrar un texto más claro leyendo el inventario local, sin cambiar la validación del host).
  - **Solo supuesto:** Que un jugador nuevo en su primera partida agradecerá ver durante la esclusa inicial un recordatorio muy corto de 1 línea con los controles clave (correr, agacharse, linterna, pausa) que desaparece en cuanto se abre la puerta de acceso.
- **Archivos que tocaría:**
  - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`
  - `Assets/_Project/Code/UI/Prototype/HidingHud.cs`
  - (Sin tocar red ni validación del host en `NetworkDoor`/`NetworkGenerator`).
- **Dificultad:** Baja.
- **Riesgo de romper algo:** Bajo. Cambios únicamente de presentación en el HUD.
- **Cómo lo probarías en Unity:**
  1. Entra al laboratorio: en la esclusa inicial verás el recordatorio discreto de controles básicos y al cruzar desaparecerá.
  2. Enciende la linterna: el texto de abajo a la derecha debe cambiar de *"encender"* a *"apagar"*.
  3. Métete en una taquilla con la linterna encendida: debe avisarte en pantalla de que la linterna sigue encendida y con qué botón apagarla o salir.
  4. Agáchate: debe aparecer un aviso discreto de sigilo. Acércate al generador sin fusible y luego con fusible, y a la puerta cerrada sin llave y con llave, comprobando que el texto es claro.

---

### 5. Subtítulos opcionales de sonidos importantes con dirección aproximada (sin revelar la criatura)
- **Área:** Accesibilidad (subtítulos de sonidos).
- **Qué problema resuelve:**
  - El juego depende muchísimo del oído (el propio panel de opciones dice *"auriculares: se oye por dónde viene"*). Quien juega sin sonido, con volumen bajo o tiene pérdida auditiva se pierde señales críticas: puertas abriéndose, el generador arrancando, el ascensor llegando, goteras (agua que corta el rastro), reanimaciones o la proximidad del peligro.
- **En qué me baso:**
  - **Comprobado en el código:**
    - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`, línea 128: reconoce que se depende de oír por dónde viene el peligro.
    - Revisados `Assets/_Project/Code/UI/`, `Assets/_Project/Code/World/Audio/` y `Assets/_Project/Code/World/Interaction/`: no existe ningún sistema de subtítulos ni avisos visuales de audio.
    - En `Assets/_Project/Code/World/` ya existen los puntos locales donde suenan puertas (`NetworkDoor.cs` L76), generador (`NetworkGenerator.cs` L54, L73), consolas (`NetworkConsole.cs` L38), ascensor (`NetworkElevator.cs` L56), escondites (`HidingSpot.cs` L83), goteras (`DripAudio.cs` L18) y peligro cercano (`ThreatSense.Level` en `IVitals.cs` L70).
    - Regla **D-07** (`Docs/DECISIONS.md`): la identidad de la criatura es desconocida; por eso los subtítulos deben usar descripciones neutras (ej. *"Puerta abriéndose"*, *"Generador arrancando"*, *"Ascensor llegando"*, *"Latido acelerado"*) sin nombrar nunca ninguna criatura.
  - **Solo supuesto:** Que los jugadores que activen esta opción querrán también ver sonidos de las criaturas (pasos, golpes en puerta, arañazos). Como por tus reglas no tocaré `Creatures/`, dejaré el servicio de subtítulos listo en `World` con una sola llamada (`SoundSubtitles.Report(posición, texto)`) para que Claude conecte los sonidos de criaturas cuando quiera.
- **Archivos que tocaría:**
  - Nuevo archivo de modelo/registro ligero en `Assets/_Project/Code/World/Audio/SoundSubtitles.cs` (lógica pura testable en EditMode: lista circular de últimos avisos, dirección izquierda/derecha/centro según posición de cámara, tiempo de vida).
  - Pequeños avisos en `NetworkDoor.cs`, `NetworkGenerator.cs`, `NetworkConsole.cs`, `NetworkElevator.cs`, `HidingSpot.cs`, `DripAudio.cs` y `HeartbeatAudio.cs` (solo en el lado visual/sonoro local).
  - Dibujo del bloque de subtítulos en `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs` (o una clase interna `SubtitlesHud.cs` en `UI/Prototype/`) + interruptor en `OptionsPanel.cs`.
  - Pruebas unitarias en `Assets/_Project/Code/Tests/EditMode/`.
- **Dificultad:** Media.
- **Riesgo de romper algo:** Bajo. Si está desactivado (valor por defecto), no dibuja nada y no afecta al rendimiento ni a la red.
- **Cómo lo probarías en Unity:**
  1. Activa *"Subtítulos de sonidos"* en *Opciones → Sonido*.
  2. Abre una puerta a tu izquierda o derecha, activa la consola, arranca el generador y acércate a una gotera: verás etiquetas discretas abajo con dirección (`←`, `→` o centro) que desaparecen solas tras un par de segundos.
  3. Desactiva la opción y verifica que no aparece nada.

---

### 6. Quitar asignaciones de memoria por fotograma en el HUD y el texto de objetivos
- **Área:** Rendimiento (basura de memoria / micro-tirones).
- **Qué problema resuelve:**
  - Aunque el juego ya corre a más de 100 FPS en un PC con RTX 3060, el HUD provisional genera decenas de objetos temporales en **cada fotograma** (varias veces por fotograma porque Unity llama a `OnGUI` en `Layout`, `Repaint` y eventos). Eso provoca recogidas de basura periódicas (micro-tirones) y va contra el principio técnico del proyecto (`Docs/TECHNICAL_DESIGN.md` §2.5: *"estructuras sin asignaciones por frame"*).
- **En qué me baso:**
  - **Comprobado en el código:**
    - `Assets/_Project/Code/UI/Prototype/HudSkin.cs`, líneas 98–104 (`Label`) y 190–197 (`Shadowed`): cada llamada crea dos `new GUIStyle(...)`.
    - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`, líneas 449–458 (`DrawCrosshair`): crea `new GUIContent(action)` y otro `new GUIStyle(style)` al apuntar a cualquier objeto.
    - `Assets/_Project/Code/Missions/Network/LabMission.cs`, líneas 47–49: la propiedad `Objective` ejecuta `systems.Count(...)`, `systems.Where(...).Select(...)` y `string.Join(...)` cada vez que el HUD la consulta durante la etapa `RestoreSystems`.
    - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`, líneas 73, 79, 80, 116, 140–143: crea arrays temporales en cada llamada a `OnGUI`.
  - **Solo supuesto:** Que en PCs más modestos o en partidas largas de 20–40 minutos estas asignaciones continuas se noten en forma de pequeños tirones de fotogramas.
- **Archivos que tocaría:**
  - `Assets/_Project/Code/UI/Prototype/HudSkin.cs` (caché de estilos por tamaño/alineación/negrita y reutilización de estilo de sombra)
  - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`
  - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs` (arrays `static readonly`)
  - `Assets/_Project/Code/Missions/Network/LabMission.cs` (cachear el texto de `RestoreSystems` solo cuando cambie cuántas consolas están activas; no altera la red ni los `NetworkVariable`).
- **Dificultad:** Baja.
- **Riesgo de romper algo:** Bajo. El aspecto visual del HUD queda idéntico; conviene comprobar que al cambiar resolución o tamaño de ventana la caché se reconstruye bien.
- **Cómo lo probarías en Unity:**
  1. Abre el Profiler de Unity (módulo *CPU Usage* / *GC Alloc*) en partida durante la etapa *"Restablece los sistemas"*.
  2. Compara los KB de *GC Alloc* de `ConnectionMenu.OnGUI` antes y después: debería bajar drásticamente.
  3. Cambia el tamaño de la ventana Game y verifica que todos los textos y colores se ven igual que antes.

---

### 7. Tamaño de texto configurable y desplazamiento vertical en el panel de Opciones
- **Área:** Accesibilidad (tamaño de texto) y Menús/HUD.
- **Qué problema resuelve:**
  - En pantallas de 720p, portátiles o para personas con dificultad visual, muchos textos del HUD (tamaño base 12–14 en `ConnectionMenu.cs` y `VitalsHud.cs`) resultan demasiado pequeños.
  - Además, el panel de *Opciones* tiene una altura fija sin barra de desplazamiento: en las pestañas *Gráficos* y *Controles* las filas ya rozan el borde inferior (unos 640 px de 700 px a 1080p); si el texto crece o se añaden opciones nuevas de accesibilidad, las últimas filas se saldrán de la caja.
- **En qué me baso:**
  - **Comprobado en el código:**
    - `Assets/_Project/Code/UI/Prototype/HudSkin.cs`, líneas 52–53: `Scale => Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);` — no existe ningún factor de tamaño elegido por el jugador.
    - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`, líneas 205, 320, 401, 433 y `VitalsHud.cs`, líneas 65, 81: usan tamaños 12–13 que a 720p bajan a ~9 px reales.
    - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`, líneas 63–68 y 132–145: dibuja filas seguidas sin `GUI.BeginScrollView` y sin ajustar la vista al elemento enfocado con mando.
  - **Solo supuesto:** Que al poner texto *Grande* o *Muy grande* hará falta ajustar algunos anchos de cajas en `ConnectionMenu.cs` para que ningún rótulo se monte encima de otro.
- **Archivos que tocaría:**
  - `Assets/_Project/Code/UI/Prototype/HudSkin.cs`
  - `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`
  - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`
  - `Assets/_Project/Code/UI/Prototype/VitalsHud.cs`
- **Dificultad:** Media.
- **Riesgo de romper algo:** Medio (solo visual: riesgo de que algún texto se corte o solape en resoluciones bajas si no se prueba en 1280×720 y 1920×1080).
- **Cómo lo probarías en Unity:**
  1. En la vista Game a 1280×720 y 1920×1080, cambia *"Tamaño de texto"* entre *Normal*, *Grande* y *Muy grande*.
  2. Recorre las tres pestañas de *Opciones* con ratón y con mando comprobando que el panel hace scroll automáticamente hacia la fila seleccionada.
  3. Entra en partida y verifica que objetivo, inventario, linterna, avisos de interacción y estado derribado/espectador se leen completos sin pisarse.

---

### 8. Más tensión con lo que ya existe: respiración al agotarse o esconderse y aviso de progreso cooperativo
- **Área:** Ambiente y tensión (sin descargar ni crear assets nuevos).
- **Qué problema resuelve:**
  - Cuando corres hasta agotar la resistencia, solo cambia el color de una barra fina en pantalla: no oyes a tu personaje jadear, lo que resta sensación física de huida.
  - Cuando estás escondido y la criatura pasa pegada a la taquilla, la rendija se mueve igual de tranquila que si no hubiera nadie cerca.
  - Cuando un compañero activa un sistema en otra punta del laboratorio, el texto de arriba cambia en silencio y es fácil no darse cuenta si estás concentrado en no hacer ruido.
- **En qué me baso:**
  - **Comprobado en el código:**
    - `Assets/_Project/Code/Players/Network/PlayerMotor.cs`, líneas 56–57 y 151: ya expone `Stamina01` e `IsExhausted`, pero ningún componente reproduce audio local de cansancio.
    - `Assets/_Project/Code/World/Interaction/ProceduralSounds.cs`, líneas 58–59 y 66–67: ya tiene `ProceduralSounds.Gasp` y el generador `ProceduralSounds.Soft(...)`, y `HeartbeatAudio.cs` ya lee `ThreatSense.Level`.
    - `Assets/_Project/Code/UI/Prototype/HidingHud.cs`, línea 23: el ritmo de respiración `Mathf.Sin(Time.unscaledTime * 1.5f)` es constante y no reacciona a `ThreatSense.Level`.
    - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`, línea 88: `OnStageChanged` solo actualiza `stageChangedAt` para el texto, sin señal sonora discreta.
  - **Solo supuesto:** Que oír una respiración corta y baja al agotar la resistencia (solo en tus auriculares, **sin emitir estímulo** para no cambiar el balance de las criaturas) y notar la respiración agitada en el escondite cuando el peligro sube aumentará bastante la tensión.
- **Archivos que tocaría:**
  - `Assets/_Project/Code/World/Vitals/HeartbeatAudio.cs` (o un componente hermano pequeño en `World/Vitals/`)
  - `Assets/_Project/Code/UI/Prototype/HidingHud.cs`
  - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs` (o componente local escuchando `LabMission.StageChanged`).
- **Dificultad:** Media.
- **Riesgo de romper algo:** Bajo. Son sonidos/efectos 100 % locales de presentación; no generan estímulos en `StimulusService` ni alteran la red.
- **Cómo lo probarías en Unity:**
  1. Corre hasta vaciar la resistencia: deberías oír una respiración agitada breve que se calma al recuperar aire.
  2. Escóndete en una taquilla y deja que una criatura pase cerca: el movimiento suave de la rendija debe acelerarse ligeramente junto al latido (salvo si activas *"Reducir movimiento de cámara"*).
  3. Completa un paso de misión (por ejemplo encender el generador o un sistema) y confirma que se oye un aviso breve y discreto que no tapa los sonidos de la criatura.

---

### 9. Claridad en la fase de extracción (ascensor): confirmar si estás dentro y cuándo se cierran las puertas
- **Área:** Claridad y HUD.
- **Qué problema resuelve:**
  - Cuando llamas al ascensor, tarda 8 segundos en llegar (`WaitForElevator`), pero el HUD solo dice *"El ascensor está llegando"* sin ninguna señal de cuánto queda.
  - Una vez abierto (`Gather`), hay que esperar 3 segundos con todos dentro y luego 1,6 segundos mientras se cierran las puertas; si un jugador se asoma al borde sin saber si cuenta como «dentro» (`elevator.Contains`), el cierre se cancela y las puertas vuelven a abrirse sin explicar por qué.
- **En qué me baso:**
  - **Comprobado en el código:**
    - `Assets/_Project/Code/World/Extraction/NetworkElevator.cs`, líneas 24–25, 99 y 104: `arrivalSeconds = 8f`, `doorSeconds = 1.6f`, y el método público `Contains(Vector3 feet)` ya existe en todos los equipos.
    - `Assets/_Project/Code/Missions/Network/LabMission.cs`, líneas 24 y 132–153: `gatherSeconds = 3f` y si alguien sale en `ElevatorState.Closing` llama a `ServerReopen()`.
    - `Assets/_Project/Code/Missions/Model/MissionModel.cs`, líneas 67–68: textos fijos `"El ascensor está llegando"` y `"Reuníos en el ascensor ({inside}/{connected})"`.
  - **Solo supuesto:** Que en momentos de pánico final, saber de un vistazo *"Estás dentro · cerrando puertas"* frente a *"Entra en el ascensor (0/1)"* evita muertes frustrantes en el umbral.
- **Archivos que tocaría:**
  - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs` (solo lectura de `LabMission.Instance.Elevator.State` y `Contains(...)`, sin tocar la lógica autoritativa del host ni la red).
- **Dificultad:** Baja.
- **Riesgo de romper algo:** Bajo. No modifica `NetworkElevator` ni la condición de victoria en `LabMission`.
- **Cómo lo probarías en Unity:**
  1. Completa los objetivos y llama al ascensor en la consola de extracción.
  2. Al abrirse, quédate justo fuera y luego entra en la cabina: el HUD debe indicar claramente cuándo estás dentro y avisar mientras las puertas se están cerrando.
  3. Sal un paso antes de que cierren del todo y comprueba que vuelve a avisar de que falta gente dentro.

---

### 10. Proteger contra posibles errores de referencia nula en HUD/espectador y micro-optimizaciones en `PlayerSpectator` y `CharacterAnimator`
- **Área:** Fallos probables y rendimiento.
- **Qué problema resuelve:**
  1. En dos sitios del HUD se encadena `.GetComponent<...>()` sin comprobar si devuelve `null`; si un jugador al que observas como espectador se desconecta justo entre `LateUpdate` y `OnGUI`, Unity lanzará una `NullReferenceException` y dejará de dibujar el resto del HUD ese fotograma.
  2. Mientras estás en modo espectador, cada `LateUpdate` llama a `Physics.SphereCastAll(...)` (crea un array nuevo en cada fotograma).
  3. Mientras un personaje entra en un contenedor o está derribado, `CharacterAnimator.LateUpdate` crea un array `new[] { -1f, 1f }` en cada fotograma.
- **En qué me baso:**
  - **Comprobado en el código:**
    - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`, línea 296: `local.GetComponent<PlayerVitals>().IsDowned` (mientras que 12 líneas antes, en la 284, sí usa `TryGetComponent`).
    - `Assets/_Project/Code/UI/Prototype/VitalsHud.cs`, línea 78: `spectator.Watching.GetComponent<PlayerIdentity>().DisplayName` (y línea 95: `v.GetComponent<PlayerIdentity>().DisplayName`) sin comprobar nulo.
    - `Assets/_Project/Code/Players/Vitals/PlayerSpectator.cs`, línea 92: `Physics.SphereCastAll(...)` en cada `LateUpdate`; línea 60: `new List<PlayerVitals>()` al cambiar de objetivo.
    - `Assets/_Project/Code/Players/Visuals/CharacterAnimator.cs`, líneas 145 y 181: `foreach (float side in new[] { -1f, 1f })` en `LateUpdate`.
  - **Solo supuesto:** Que el fallo de `VitalsHud.cs` línea 78 ocurriría especialmente en partidas multijugador cuando el compañero al que especteas se cae de la red.
- **Archivos que tocaría:**
  - `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`
  - `Assets/_Project/Code/UI/Prototype/VitalsHud.cs`
  - `Assets/_Project/Code/Players/Vitals/PlayerSpectator.cs`
  - `Assets/_Project/Code/Players/Visuals/CharacterAnimator.cs`
- **Dificultad:** Baja.
- **Riesgo de romper algo:** Bajo. Son cambios puntuales y locales que conservan exactamente el mismo comportamiento.
- **Cómo lo probarías en Unity:**
  1. Juega en dos procesos o en pruebas PlayMode, muere para entrar en modo espectador y cambia de compañero o cierra el cliente observado: no debe salir ningún error en la consola.
  2. Revisa en el Profiler que `PlayerSpectator.LateUpdate` y `CharacterAnimator.LateUpdate` dejan de marcar *GC Alloc*.

---

## Notas extra fuera de mi alcance (detectadas en el código, solo para aviso a Claude — sin tocar)

Estos hallazgos están en áreas reservadas (criaturas, iluminación/escena o futuras 2 criaturas) y **no** los tocaré salvo que se indique otra cosa:

1. **Preparación para 2 criaturas simultáneas (D-06):**
   - `Assets/_Project/Code/World/Vitals/IVitals.cs`, líneas 88–92 (`ThreatSense.Report`): sobrescribe `level` con el último valor recibido en lugar de conservar el máximo del fotograma.
   - `Assets/_Project/Code/World/Power/Dread.cs`, líneas 16–20 (`Dread.Report`): guarda una única posición `source`.
   - Hoy con 1 criatura funciona bien, pero cuando el Director saque 2 criaturas a la vez, la más lejana podría pisar el latido/viñeta y el parpadeo de luces de la más cercana.
2. **Destello y sacudida de captura:**
   - `Assets/_Project/Code/Creatures/Core/Runtime/CreatureJumpscare.cs`, líneas 193–196: cuando se implemente la mejora #3 (accesibilidad), bastará con que Claude lea ahí la preferencia de movimiento/destellos reducidos.
3. **Selección de cámara y ordenación en `LampShadows`:**
   - `Assets/_Project/Code/World/Power/LampShadows.cs`, líneas 147–151: `View()` devuelve `cameras[0]` sin saltar cámaras con `targetTexture != null` (a diferencia de `AirDust.cs` línea 15). Además, en la línea 130 `seen.IndexOf(lamp)` busca linealmente dentro de un bucle; guardar el rango en cada `Lamp` evitaría la búsqueda repetida.
