# Encargo 011 — Antigravity: opciones y accesibilidad, objetos nuevos y cinemática final

SOMETHING WAITS (Unity 6000.6.2f1, URP, C#, NGO, host autoritativo). Responde siempre en español.
Carpeta: `C:\Proyectos\SOMETHING-WAITS-IDEAS`. Rama: `gemini/ideas-009`.

**Son tres fases. Haz solo la que te diga el usuario. Al acabarla, entrega su informe y PARA.**

## PASO 0 — Poner la carpeta al día (solo la primera vez)
1. `git status`. Tienes sin guardar una prueba tuya en `Assets/_Project/Code/Tests/PlayMode/Ideas010LabTests.cs`. Haz un commit local solo con ese archivo.
2. `git fetch origin` y `git merge origin/main`. En este encargo tienes permiso para ese merge. No debería haber conflictos: si los hay, `git merge --abort`, para y avisa.
3. Comprueba que existe `ResidentBrain.WallStage`. Si no está, `main` no tiene lo último: para y avisa.
4. No guardes en ningún commit los materiales de `Art/Materials` ni `UniversalRenderPipelineGlobalSettings.asset`: Unity los ensucia al abrir o probar.

## REGLAS DE TODO EL ENCARGO
1. Lee `AGENTS.md` y `Docs/DECISIONS.md` (sobre todo D-07, D-08, D-16, D-18, D-19, D-20, D-21 y D-22).
2. Trabaja solo en tu carpeta. No abras ni cambies `SOMETHING-WAITS-GEMINI`: ahí trabaja Claude.
3. No toques `Creatures/Resident/**`, `WallResidentBuilder.cs`, `WallResidentTests.cs` ni `Docs/DECISIONS.md`. Lo que habría que apuntar en decisiones va en el informe.
4. El cliente solicita; el host valida y aplica. Nadie se fía de datos que mande el cliente. Todos ven lo mismo, también quien se reconecta.
5. Las criaturas solo usan lo que perciben. Nada las mata ni les hace daño.
6. Balance en ScriptableObjects. Lógica pura separada de MonoBehaviour. Sin paquetes nuevos, voces falsas ni Imitador. No toques el chat de voz.
7. Modelos y sonidos hechos por código, como los del juego. No copies modelos, texturas, etiquetas ni diseños de otros. Los sonidos nuevos se apuntan en `Docs/AUDIO_SOURCES.md`.
8. En archivos que ya existen, el cambio mínimo. Reutiliza lo que hay antes de crear otro sistema.
9. Commits locales por parte, añadiendo archivos por su nombre. Sin push, rebase, reset, clean, checkout de archivos ni stash.
10. Con Unity cerrado en tu carpeta para las pruebas en batch. No cierres un Unity que no hayas abierto tú: avisa.

---

# FASE 1 — Controles, accesibilidad y tensión

Solo código de jugador e interfaz. **No regeneres el laboratorio.** Parte de `Docs/handoff/gemini-mejoras.md`, pero esa lista es vieja: los números de línea no valen. Ya están hechas y NO se repiten la 1, la 4, la caché de estilos de la 6, el desplazamiento de Opciones de la 7 y la 9.

1. **Agacharse con un toque** (`PlayerInputReader`, `PlayerPreferences`, `OptionsPanel`). Opción apagada por defecto. Mira cómo funciona ya `SprintToggle` en `PlayerInputReader`. Correr te levanta. El estado se limpia al ser derribado, esconderte, reaparecer o abrir un menú. Bajo techo bajo no te levanta. No cambies la validación del host.
2. **Invertir eje vertical también en el ratón**, separado del stick.
3. **Reducir movimiento de cámara**: vaivén al andar, inclinación en escondites, cámara del menú, sacudidas de los sustos y de las cinemáticas. No quita el susto: solo la sacudida.
4. **Reducir parpadeos**: `FlickerLight`, `Dread`, linterna con batería crítica, luz de los sustos y luz de la cabina en `EscapeCamera`. Cambia los destellos rápidos por variaciones lentas. El aviso de peligro y de batería baja debe seguir notándose.
   - 3 y 4 son locales de cada jugador. En `CreatureJumpscare.cs` limítate a multiplicar la sacudida y el parpadeo por la preferencia: no cambies tiempos, cámara ni cara. `ResidentJumpscare.cs` no se toca.
5. **Tamaño de texto**: Normal, Grande y Muy grande. Nada se corta ni se pisa a 1280×720 y 1920×1080: objetivo, inventario, linterna, avisos, derribado, Opciones, resultados e informe final.
6. **Subtítulos de sonidos**, apagados por defecto: texto neutro y dirección (izquierda, derecha, delante, detrás). Solo de sonidos que ese jugador puede oír de verdad desde donde está. Puertas, generador, consolas, ascensor, válvula de vapor, alarma del sensor y latido. **Nunca nombran ni describen a la criatura** (D-07) y no dan más información que el sonido.
7. **Respiración**: jadeo corto al agotar la resistencia y rendija del escondite más agitada con peligro cerca (`ThreatSense.Level`). Es local: no emite estímulos ni la oyen las criaturas. Respeta la opción 3.
8. **Aviso suave** cuando el equipo completa un paso de la misión.
9. **Errores**: revisa los `GetComponent` sin comprobar en HUD y espectador si el jugador observado se desconecta. Quita la memoria que crean por fotograma `PlayerSpectator` (`SphereCastAll`) y `CharacterAnimator` (`new[] { -1f, 1f }`) sin cambiar lo que hacen.

**Pruebas:** EditMode de la lógica nueva y de que las opciones se guardan. PlayMode: agacharse con un toque (levantarse, correr, derribo, escondite, techo bajo). Capturas del HUD con los tres tamaños a las dos resoluciones: míralas tú.

---

# FASE 2 — Tres objetos: bengala, jeringa y cuña

Estudia primero el **mono de cuerda**, que ya hace casi todo: `ItemKind.Decoy`, `NetworkDecoy`, `DecoySettings`, `DecoyScatter`, `PlayerInventory.ThrowDecoyRpc` y `PrototypeAssetBuilder.Decoy.cs` (`BuildDecoyOnly`).

**Común**
- Los tres ocupan un hueco; siguen siendo 4. Son de un solo uso y **nunca obligatorios**. No cambies cuántos objetos obligatorios hay ni dónde salen.
- Añade los `ItemKind` nuevos al final, con número propio. No cambies los existentes ni los identificadores del catálogo.
- Reparto con la semilla, en sitios que queden libres DESPUÉS de los obligatorios y las pilas. Cantidades por partida en el ScriptableObject. Valores iniciales: Fácil 2 de cada, Normal 2 bengalas + 1 jeringa + 2 cuñas, Difícil 1 de cada, Pesadilla 1 bengala + 1 jeringa.
- Icono propio en color, contorno al apuntar, objeto visible en la mano (primera y tercera persona) y aviso con el botón correcto en teclado y mando.

**1. Bengala** (diseño ya aprobado por el usuario)
- Tubo de unos 30 cm: mitad blanca, mitad roja, tapa negra y etiqueta propia «BENGALA DE EMERGENCIA». Se sujeta por la parte roja, con la punta hacia delante y arriba, lejos de la cara.
- Primer uso: se enciende (raspado, chisporroteo, luz roja, chispas y poco humo). Segundo uso: se lanza y sigue ardiendo en el suelo. También si la sueltas o te derriban.
- Arde 30 s en total desde que se enciende, se apaga poco a poco y queda un tubo inútil. No se puede guardar apagada. Cambiar de hueco, lanzarla o reconectarse no reinicia el tiempo.
- Para las criaturas es luz de verdad: añádela en `CreatureSenses` junto a la linterna, con alcance de unos 6 m y vista directa. Cada cerebro reacciona como ya lo hace a la linterna (`Percepts.InLight`). Hoy el Observador solo se quema si además alguien lo mira de cerca, y el Trepador esquiva la luz cuando está colgado: compruébalo y no cambies esas reglas. El Dweller dentro de la pared la ignora. `LightFrom` es la posición de la bengala, nunca la del jugador.
- Contrapartida: una criatura que VE la llama a lo lejos puede ir a investigar ese punto. El vapor corta esa vista. No cambies otras conductas.
- Con «Reducir parpadeos», su luz varía despacio.

**2. Jeringa de adrenalina**
- Apuntando de cerca a un compañero derribado, lo levanta en 1 s en vez del tiempo normal. Usa el camino de reanimar que ya existe en `PlayerVitals`. Ojo: `ServerRecover` solo cuenta la reanimación en el informe final si había un reanimador puesto; comprueba que esta también cuenta.
- El host comprueba distancia, vista, que siga derribado y que tengas la jeringa. Solo se gasta si lo levanta. Dos jugadores a la vez gastan una.
- No sirve para uno mismo, ni cambia la segunda oportunidad en solitario (D-18), ni revive a un muerto (D-09). Con un solo jugador no aparece: en su lugar sale otra cuña.

**3. Cuña para puertas**
- Se pone en una puerta de bisagra cerrada. La criatura tarda 5 s más en forzarla, y entonces la cuña se rompe. No funciona en puertas correderas, persianas, compuertas ni la del ascensor.
- Cualquier jugador la quita por cualquiera de los dos lados en 1 s y la recupera. **Nunca puede encerrar a nadie** ni impedir terminar la partida.
- Se ve en la puerta desde los dos lados. Ponerla hace un ruido flojo. Engánchala donde `CreatureAgent.UpdateDoor` calcula el tiempo de forzar: una línea en el host.
- El Dweller dentro de la pared pasa sin tocar puertas: eso no cambia. Cuando anda suelto, sí le afecta.

**Mapa y prefabs**
- Crea los objetos y prefabs con un método propio, como `BuildDecoyOnly`. Nunca `BuildAll`.
- Regenera SOLO con `SomethingWaits.DebugTools.Editor.PrototypeAssetBuilder.BuildLabOnly` y, **justo después, siempre**, `SomethingWaits.DebugTools.Editor.WallResidentBuilder.Build`. Sin ese segundo paso el Dweller se queda con las paredes antiguas.

**Pruebas:** EditMode de tiempos, reparto (500 semillas por dificultad, sin quitar sitio a los obligatorios) y reglas de la jeringa y la cuña. PlayMode: la bengala en el suelo alumbra a la criatura (`InLight`) sin decir dónde está el jugador, no atraviesa paredes y se apaga a los 30 s; la jeringa levanta y se gasta una sola vez; la cuña retrasa a la criatura y cualquiera la quita. Además `DecoyTests`, `DartTests`, `ItemScatterSceneTests`, `LabMissionTests` y `WallResidentTests`. Capturas de cada objeto en la mano, en el suelo y en uso.

---

# FASE 3 — Cinemática final

Existe y funciona: `EscapeSequence` (host, reloj y votos), `EscapeCamera` (planos), `EscapeHud` y `PrototypeAssetBuilder.Escape.cs` (decorado). **Mejórala, no la rehagas.** Mantén: la lanza el host, todos la ven a la vez, se omite solo si votan todos, no salen los caídos y después van resultados e informe. Duración máxima: 38 s.

**Lo que falla ahora, visto en capturas**
- Siempre sale el Rastreador, aunque la partida fuera con otra criatura.
- La criatura es una estatua: se desliza hacia la puerta sin mover las patas.
- La subida por el hueco (13,8–17,2 s) es casi negra y parece quieta.
- El plano del fondo (17,2–20,6 s) no se entiende: una pared tapa media pantalla.
- En el rellano se ve el vacío azul a los lados de la pared del ascensor.
- Los personajes son estatuas y, al llegar arriba, nadie sale. No hay sensación de haber escapado.

**Lo que se pide**
1. **La criatura de esa partida.** El host elige una de las que había y todos ven la misma. Copias solo visuales de los seis modelos, sin cerebro ni red, y activa solo la que toca. Si hay varias, la última que persiguió a alguien; si no hay dato, la primera. Lee `ResidentWallBody`, pero no lo cambies: el Dweller usa aquí su cuerpo entero.
2. **Que se mueva**: corre hacia las puertas y las golpea con una pose propia. Mete una garra o un brazo por la rendija antes de que se cierren del todo; las puertas la empujan fuera.
3. **Dentro**: respiran, se sobresaltan con cada golpe y se miran. Que no se atraviesen entre ellos con 6. La abolladura crece y la luz falla.
4. **Subida**: que se note la velocidad, con lámparas pasando, cables, vibración y luz de la cabina en las paredes. Que se vea bien también en calidad Baja.
5. **Desde abajo**: plano limpio, con la cabina alejándose y la criatura entera mirando. Un sonido suyo suave, sin grito fuerte.
6. **Fuera**: las puertas se abren, un momento de silencio y el grupo **sale andando** a la lluvia. Más luz para verles la silueta. Un compañero ayuda a otro si salieron dos o más. Quien sale solo mira atrás.
7. **Remate**: último plano del edificio desde lejos. Se enciende una luz roja en una ventana, o algo se mueve detrás del cristal, y corte a negro. Sutil y sin susto de volumen.
8. Tapa los vacíos del rellano. Subtítulos secos, sin explicar de más. Si faltó alguien, que se note en el plano exterior con un hueco en el grupo.
9. Respeta «Reducir movimiento de cámara», «Reducir parpadeos» y el tamaño de texto. Si la Fase 1 aún no está hecha, déjalo preparado y dilo.

Si una criatura no encaja en un plano, cambia la cámara para ella; no dejes que atraviese paredes. El decorado sigue lejos del mapa, inactivo durante la partida y sin colliders. Regenera con los **dos** pasos de la Fase 2.

**Pruebas:** `EscapeTests`, `IntroTests`, `LabMissionTests` y pruebas nuevas: sale la criatura de la partida (las 6), con 1 y con 6 jugadores, omitir por votación en cualquier momento deja todo recogido, y un cliente ve la misma criatura que el host. Capturas de cada plano con las 6 criaturas, y de 1, 2 y 6 personajes. **Míralas todas y corrige lo que se vea negro, tapado o atravesado antes de entregar.**

---

## PRUEBAS EN TODAS LAS FASES
- `Tools\run-editmode-tests.ps1` completo. PlayMode solo con `-Platform PlayMode -Graphics -Filter 'A|B'`. La tanda completa la pasa Claude.
- Las 3 pruebas `TheBlowIsQuickButFair` con `AndandoYCorre` ya fallaban: no las cambies.
- No digas que algo pasa si no lo has ejecutado.

## NO HAGAS
Cierres de emergencia, sobrecarga eléctrica, cooperación obligatoria, huellas húmedas, criaturas nuevas, cambios de dificultad ni nada de La Paciente o el nivel 2.

## ENTREGA DE CADA FASE
`Docs/handoff/REPORT_ANTIGRAVITY_011_FASE_N.md`, breve:
1. Archivos nuevos y cambiados.
2. Pruebas ejecutadas, con números.
3. Qué no has comprobado y qué necesita dos jugadores.
4. Valores de balance elegidos.
5. Dudas para el usuario.

Después, PARA y avisa.
