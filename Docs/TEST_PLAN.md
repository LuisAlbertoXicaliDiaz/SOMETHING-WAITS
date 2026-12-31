# Plan de pruebas — SOMETHING WAITS

> Versión 0.1. Se amplía en cada fase.

## 1. Niveles
| Nivel | Herramienta | Qué cubre |
|---|---|---|
| Unitarias (EditMode) | Unity Test Framework | Lógica pura: memoria, deterioro, confianza, selección determinista, compatibilidad, presión, Run Composer |
| Arquitectura (EditMode) | Test sobre `.asmdef` | Dirección de dependencias; el núcleo de criaturas no referencia criaturas concretas |
| Integración (PlayMode) | Unity Test Framework | Sensores, navegación, spawn de red, cambios de estado |
| Multijugador | Multiplayer Play Mode (≤4) + builds independientes (5–6) | Host/cliente, solicitudes inválidas, desconexión, latencia y pérdida simuladas |
| Rendimiento | Profiler, Memory Profiler, Multiplayer Tools | Caso peor: 2 criaturas + 6 jugadores |
| Playtest | Sesiones con personas | ¿Se percibe la adaptación? ¿Es justa? ¿Da miedo? |

## 2. Fase 0 — criterios
- [x] El proyecto compila en batch con Unity 6000.6.2f1 sin errores ni advertencias de C# (2026-12-10).
- [x] Paquetes fijados y resueltos (`PackageVersionTests`).
- [x] Tests EditMode de arquitectura pasan: 8/8 (`Tools/run-editmode-tests.ps1`).
- [ ] Apertura del proyecto en el Editor con interfaz gráfica (pendiente: la hace el responsable del proyecto).

## 2b. Fase 1 — seguimiento
Estado por hito y pruebas manuales en [`PHASE1_PROTOTYPE.md`](PHASE1_PROTOTYPE.md).
- Tests EditMode: `Tools/run-editmode-tests.ps1`
- Tests PlayMode (host real en un proceso): `Tools/run-editmode-tests.ps1 -Platform PlayMode`
- Regenerar prefab y escena de prueba: `Tools/run-editmode-tests.ps1 -BuildPrototypeAssets`
- Tests de imagen: añadir `-Graphics`.
- Partida con 2–6 procesos reales: jugador automático del juego compilado (`PHASE1_PROTOTYPE.md` §17). Corre en un solo equipo: latencia y redes reales se prueban a mano.

## 2c. Fase 2 — seguimiento
Resultados y pruebas manuales en [`PHASE2_CREATURE.md`](PHASE2_CREATURE.md) §6 y §7.

## 2d. Dogdi (The Hound) — pruebas manuales pendientes

Con una persona:
1. Los corrales del Bioterio, sin corriente y con ella: ¿está bastante oscuro el rincón y se ven los dos ojos a tiempo?
2. Sin linterna, esperar delante de los ojos: ladra, salta y persigue unos segundos.
3. Alumbrarlo mientras acecha: a menos de 9 m gruñe, ladra y salta igual; de más lejos cierra los ojos y va a un rincón más cercano a ti. Persiguiendo, mantenerle la linterna en la cara 1,5 s (Normal) lo echa. ¿Se puede esquivar el salto apartándose?
4. Acercarse a la celda: la primera vez gruñe y no ataca. Dentro no muerde nunca.
5. Abrir el candado manteniendo pulsado, con teclado y con mando; coger la credencial y leer el diario.
6. Oír ladrido, gruñido, rugido, aullido de cerca y de lejos, y el susto de la captura.
7. FPS en los corrales con Dogdi delante (el pelo es recorte por transparencia).
8. A oscuras se le ven los ojos **y la sonrisa** en rojo; al alumbrarlo o bajo una lámpara encendida, los dientes dejan de brillar. Se ve **una sola boca** a cualquier distancia, también al acercarse a unos 2 m.
9. Dos personas a su vista: sigue detrás de aquella a la que le ladró, no cambia a mitad de la carrera.
10. Quien lleva la llave de la celda cae o se desconecta: la llave queda en el suelo y otra persona puede cogerla.
11. «Crear partida», laboratorio: sale The Hound con su foto y «Leer historia», pero no se puede marcar; en el bosque no sale. Con ratón y con mando.
12. Primera cinta VHS, segundo 21: «El Programa VIGIL cuida de sus muestras.»; las dos notas del laboratorio dicen lo mismo.

Con dos equipos:
1. Los mismos ojos, en el mismo sitio, en las dos pantallas.
2. Uno abre el candado y el otro lo ve abierto; la llave se gasta para los dos.
3. Persigue a uno: el otro lo ve y lo oye igual.

## 2e. Salas con código — pruebas manuales pendientes

Automático: `RoomTests`, `JoinRoomHudTests` y `LobbyHudTests` (EditMode); `RoomSessionTests` (PlayMode, con salas fingidas); y dos o más procesos por Epic de verdad con el jugador automático: `-autoplay host|client -room archivo` (en el mismo PC, `-otro` a partir de la segunda copia).

Con una persona:
1. «Crear partida → Crear sala»: sale el casete con el código y los carretes giran. «Copiar código» y pegarlo en un chat.
2. Salir de la partida y crear otra sala sin cerrar el juego: el código es distinto.
3. «Unirse»: escribir en minúsculas, borrar, pegar con Ctrl+V y con el botón. Repetirlo **solo con el mando**.
4. Un código inventado: «NO EXISTE», y lo escrito sigue ahí.
5. Sin internet: el juego abre, crear sala falla con aviso y «Jugar solo» funciona. Al volver internet, «Volver a intentar» entra sin reiniciar.

Con el PC y la laptop, cada uno en una red (la laptop, con los datos del teléfono):
1. Entrar con el código y jugar **más de una hora** en la misma sala (a los 59 minutos se renueva el permiso de Epic), con una partida larga completa: que nadie se caiga y que la criatura, las puertas y los objetos se vean igual en los dos.
2. Salir la laptop y volver a entrar antes de bajar. Con la partida empezada no debe dejar.
3. Quien creó la sala cierra el juego: el otro vuelve al menú con el aviso.
4. Versiones distintas del juego: «OTRA VERSIÓN».
5. En un PC recién instalado, sin Visual C++: el juego abre, crear sala dice que se instale, y tras usar «Instalar si fallan las salas - Visual C++.exe» y volver a abrir, funciona.

## 2g. Criaturas que aprenden — pruebas manuales pendientes

1. Con The Guest o The Stalker, esconderse dos veces en la misma taquilla y dejar que os descubra o pierda allí. Alejarse: ¿se oye cómo la araña? ¿Queda la marca y la ven todos los jugadores?
2. Volver a esconderse en ella: ¿se entiende que ahora es peor sitio?
3. Escapar varias veces por el mismo pasillo: ¿aparecen huellas en el suelo antes de encontrarla esperando? ¿Se ven con la linterna en el laboratorio y en el bosque?
4. Con The Watcher, echarlo con la linterna dos o tres veces: ¿se queda después al borde de la luz? Apagarla: ¿viene?
5. Con The Stalker, alumbrarlo de lejos varias veces: ¿se aparta del haz en lugar de chillar?
6. ¿Resulta injusto en algún momento? Decir cuál.

## 2f. Rendimiento en equipos modestos — pruebas manuales pendientes

Con el `.exe`, en el portátil i3 y con el cargador puesto. Antes, activar Opciones → Gráficos → «Mostrar fotogramas».
1. Al abrir: ¿«Calidad general» sigue en «Bajo»? Pulsar «Restablecer»: debe quedar en «Bajo», no en «Alto».
2. Bosque, en la carretera mirando a la torre: apuntar FPS, CPU y GPU. Repetir en la antena y en lo alto de la torre.
3. Laboratorio, en el pasillo principal y en la planta alta con la luz ya dada: lo mismo.
4. Repetir 2 y 3 en «Muy bajo». ¿Se ve aceptable?
5. Andar unos minutos por el bosque: ¿aparece o desaparece algo de golpe entre la niebla? ¿Y los objetos pequeños del suelo?
6. Primera vez que aparece una criatura, se abre una puerta o se enciende una bengala: ¿sigue habiendo un tirón?
7. ¿Cuánto tarda la pantalla de carga de cada mapa?
8. Sombras de la linterna sobre muebles y cuerpos, también en «Alto» en el PC: manchas, luz que atraviese una pared o sombras que falten.
9. Con dos equipos: que en el del invitado se vea y vaya igual.
10. Cinemática inicial y final, en los dos mapas: apuntar los FPS (antes 10-20 en el bosque) y mirar que al acabar o saltarla vuelva la vista del jugador.
11. Bosque en «Bajo»: ¿se nota que algún objeto pequeño o su sombra aparezcan de golpe al acercarse?
12. Personajes: en la selección, el espejo y con otro jugador al lado, mirar las caras y el pelo de los cinco hombres, y el escote, la correa y la melena de la médica al andar, agacharse y reanimar.

## 2g. Comedor, misiones, acciones y mandos — pruebas manuales pendientes

Automático: `HoldAndMenuTests`, `MissionModelTests` y `HudBlocksTests` (EditMode); `FeedKibbleTests` y `FeedSirenTests` (PlayMode); `GamepadScreenTests` (PlayMode **con ventana**: recorre todos los menús con mandos simulados de Xbox y DualSense y deja fotos en `BuildLogs/Captures`).

Con una persona:
1. Bioterio: tocar la sirena del comedor. Baja la palanca, cae el pienso y se amontona; el sonido es el de siempre. Quedarse escondido a ver comer: el montón baja. Tocarla otra vez cuando se rellene.
2. Una partida entera leyendo solo la misión: ¿se entiende para qué es la tarjeta roja y qué toca después, sin que resulte demasiado fácil?
3. Acercarse a la celda sin la llave: la misión cambia y el candado dice qué falta. Con la llave: mantener, soltar a medias y volver a empezar.
4. En solitario, caer una vez: «Te estás levantando».
5. Con el mando de verdad, **sin tocar ratón ni teclado**, uno de Xbox y otro de PlayStation (por cable y por Bluetooth): menú, crear partida, fichas, unirse con código, opciones (las cuatro pestañas), sala, nombre, pausa, caja fuerte, notas, cintas y pantalla final. Los iconos deben ser los de ese mando.
6. Pasar del mando al ratón y al revés a mitad de un menú. Desconectar el mando en plena partida.
7. Cada distribución de mando de Opciones: en los menús, aceptar y volver siguen en los mismos botones.

Con dos personas o más:
1. Uno toca la sirena: los demás ven caer el pienso y bajar la palanca a la vez.
2. Reanimar a un compañero: quien reanima ve cuánto falta, el caído ve quién lo ayuda, y los segundos cuadran en los dos. Repetir con la Médica y con la jeringa. Apartarse a medias.
3. Uno encuentra la celda y el otro está lejos: a los dos les cambia la misión.

## 2h. Chat de voz — pruebas manuales pendientes

Automático: `VoiceTests` y `VoiceKeyTests` (EditMode); `VoiceChatTests` (PlayMode, con una voz fingida). **Ninguna prueba pasa por los servidores de Epic ni usa un micrófono.**

Antes: en el portal de Epic, política «Jugadores», Voice con `createLobbyConference` activo. El mismo `.exe` nuevo en los dos equipos y auriculares en ambos. No valen dos copias en un PC.

Con dos equipos:
1. Crear sala y entrar con el código. En la sala, mantener V: el otro oye y ve el micrófono junto al nombre. Escribir una «v» en el nombre no debe abrir el micrófono.
2. En partida, alejarse andando mientras el otro habla: entera hasta unos 4 m, se entiende bien en la misma sala y a los 35 m ya no se oye. Gritar y seguir hablando normal: no se corta. Girar la cabeza: la voz cambia de lado.
   - Con el otro hablando y «Voces» al 200 %, se siguen oyendo la cinemática, la consola y el ascensor.
   - Alguien habla a un metro o más del micrófono: no se le oye en «Normal». Susurrar junto al micrófono sí debe oírse; si no, el filtro corta demasiado.
3. Hablar con una pared en medio y con una puerta cerrada; abrirla mientras se habla.
4. Opciones → Sonido: volumen de voces, otro micrófono, micrófono abierto y silenciar al otro. Repetir con el mando (← de la cruceta en partida, Y o △ en menús). En la caja fuerte, ← mueve el selector sin abrir el micrófono.
5. Derribado: se le oye. Muerto: el vivo no le oye y él sí oye al vivo que observa.
6. Quitar el micrófono hablando y volver a ponerlo. Entrar sin micrófono, y con el permiso de micrófono de Windows quitado: se juega y se oye igual.
7. Silenciar al otro, esperar un minuto y quitarle el silencio: la fila sigue en Opciones y se le vuelve a oír. Repetir desde el otro equipo.
8. Cortar internet unos segundos al invitado: la voz vuelve sola en menos de medio minuto. Salir y entrar en otra sala: la voz vuelve.
9. En el i3: FPS con los dos hablando y sin hablar.
10. Con una criatura cerca, hablar quieto: no debe reaccionar.

Con tres: dos muertos hablan entre sí y el vivo no los oye.

**Frases rápidas:** mantener T (R3 con el mando), apuntar y soltar. El otro la lee a la derecha y sobre tu cabeza si te ve. La vista no gira mientras se elige; soltar en el centro no dice nada. Derribado se puede; muerto, no.

**Abierto (2026-12-30):** el usuario oyó la voz igual de lejos que de cerca. Con una voz fingida no se reproduce en ninguno de los dos mapas (`VoiceInLabTests`, `VoiceInForestTests`). También vio que, al pasar de micrófono abierto a tecla, dejaban de oírse los dos. Con dos conexiones reales de Epic en un PC (tono generado), el juego recibe bien en ambos casos: a 30 m no sale nada y vuelve tras cambiar de modo o de micrófono. Quedan por comprobar los micrófonos y la partida vista desde el invitado: mirar **Opciones → Sonido → «Tu micrófono» y «Oyes a…»** en los dos equipos, separados o con auriculares (en la misma habitación, el cancelador de eco puede callar a ambos). **Causa de la distancia, encontrada (2026-12-30) con dos ejecutables:** el invitado medía desde el oído apagado del otro jugador (0 m siempre) o desde la cámara general (unos 44 m, silencio); arreglado con `Ears`, y medido a 2, 12 y 30 m en los dos lados. **Causa del parpadeo y del corte:** en partida, el menú seguía en «Crear partida» o «Unirse»; volver con Esc desde la pausa hacía su apagón y cancelaba la sala de Epic, con la voz, mientras la partida seguía. Arreglado en `ConnectionMenu` y cubierto por `GoingBackFromThePauseMenuDoesNotCloseTheRoom`. Falta confirmarlo entre PC y laptop. El registro apunta ya la distancia y el volumen cada 3 s mientras llega voz.

Si algo suena robótico, a trozos o no suena, buscar `[Voz]` en `Player.log`: dice si se conectó y en qué formato llega el sonido.

## 2i. Reconexión de 60 s — pruebas manuales pendientes

Automático: `ReturnTests` (EditMode), `ReturnSessionTests` (anfitrión e invitado de verdad en un proceso, con sala fingida), `ReturnStateTests` y `ReturnInLabTests` (PlayMode). **Ninguna pasa por Epic ni corta internet de verdad:** eso solo se ve así.

Antes: el mismo `.exe` nuevo en el PC y en la laptop. «Cortar» es apagar el wifi de la laptop. En estas pruebas la laptop es la invitada, salvo en la 8.

1. En partida, con la laptop lejos de la entrada, la linterna gastada, algún objeto y la habilidad usada: cortar 15 s y volver a encender. En la laptop sale la cuenta atrás y entra sola. Comprobar sitio, personaje, nombre, objetos, batería y habilidad. En el PC se lee que se ha desconectado y que ha vuelto. Se vuelven a oír.
2. Lo mismo llevando la tarjeta roja: se queda en el suelo donde estaba y el PC puede cogerla. No aparece otra al volver.
3. Con la laptop derribada: vuelve derribada, y el PC puede levantarla. Repetir muerta: vuelve como espectadora.
4. Cortar solo 3–5 s: o ni se nota, o vuelve. Nunca dos personajes iguales.
5. Cortar más de 60 s: la laptop acaba en el menú con «Ya no se puede volver a esa partida», y con el código tampoco entra.
6. Con la laptop cortada, cerrar la partida en el PC. Al volver internet, la laptop deja de intentarlo en menos de un minuto. Sin corte: cerrar la partida en el PC lleva a la laptop al menú enseguida, sin cuenta atrás.
7. Durante la cuenta atrás, Cancelar (Esc, o B / ○ con el mando): vuelve al menú y se puede crear otra sala.
8. **Apagar el router 20 s** con los dos dentro: es el caso más dudoso, porque se cae también el anfitrión. La laptop debería volver, sin voz.
9. Cerrar el juego en la laptop con Alt+F4, abrirlo y entrar con el código antes de 60 s: recupera lo suyo.
10. Con una criatura cerca, cortar y volver: no la derriba nada mientras carga.
11. Anotar cuánto tarda en volver el i3 y cuánto tarda cada equipo en darse cuenta del corte.

Si no vuelve, mandar `Player.log` de los dos: buscar `[Epic]`, que dice por qué se cerró la conexión.

## 2j. Criaturas aturdidas — pruebas manuales pendientes

- [ ] Con la pistola de dardos, cada criatura cae de rodillas a su manera, se queda rendida y se levanta justo antes de volver a moverse.
- [ ] Al Trepador se le da colgado del techo: cae y queda sobre los antebrazos.
- [ ] Corriendo, contra una pared o en una escalera, la postura no se hunde ni atraviesa demasiado.
- [ ] Al Residente, con medio cuerpo fuera de la pared: solo se le vence el tronco.
- [ ] El cepo (4 s) y el cortocircuito (3 s) también la arrodillan y le da tiempo a levantarse.
- [ ] El otro jugador lo ve igual.

## 2k. Objetos en la mano, luz de cerca y vial — pruebas manuales pendientes

- [ ] Un compañero con una tarjeta o la llave de la celda encima la lleva en la mano izquierda, no en el pecho; cada tarjeta, de su color. Al cambiar la batería la guarda.
- [ ] Llave de la celda: pulgar encima e índice debajo, en la vista propia y vista por el otro.
- [ ] Alumbrar a un compañero a un metro: se le ve la ropa, no sale blanco. Su haz, de lado, sin rayas.
- [ ] Máquina de Dirección, entera: colocar el vial, giro, chirridos y frenada. Que enlacen, que no cansen y que el chirrido siga avisando de peligro.
- [ ] Cada tarjeta y la credencial en la mano: se lee el color, el pulgar no tapa el nombre y no atraviesa los dedos. Con luz y a oscuras.
- [ ] Las mismas en el suelo, sobre un mueble y en el inventario.
- [ ] Ante el espejo y visto por otro: apuntar con el lanzadardos parado, andando, corriendo y agachado, con y sin linterna. Ni codos por encima de la cabeza ni muñecas retorcidas.

## 2l. Versión con modo Dios — prueba manual pendiente

- [ ] Compilada con **Compilar con modo Dios**: F5 lo activa y desactiva a quien crea la partida; al invitado le avisa de que no puede. F4, F6 y F7 no hacen nada.
- [ ] Compilada con la opción de siempre: F5 no hace nada. Es la que se reparte.

## 2m. Agacharse y saltar — pruebas manuales pendientes

- [ ] Ante el espejo y visto por otro: agacharse, andar agachado en todas direcciones, levantarse y arrepentirse a medias. Con linterna, con objeto y con el lanzadardos.
- [ ] Saltar parado, andando, corriendo, de lado y hacia atrás, en primera persona y visto por el otro equipo: despega y cae a la vez en los dos.
- [ ] Correr visto por otro y ante el espejo, con y sin linterna, y pasar de andar a correr y frenar.
- [ ] La vista al caer se hunde un poco y no marea. Con «menos movimiento» en Opciones, casi nada.
- [ ] Cambiar la batería parado, andando, corriendo, agachado y mirando al suelo, en la vista propia, ante el espejo y visto por otro; también con una tarjeta o un objeto en la izquierda.
- [ ] La pila nueva: se reconoce en el suelo a oscuras, en la mano y en el inventario; al recargar se abre la tapa, cae la gastada y la nueva entra en la linterna, en la vista propia y vista por otro.
- [ ] Con mando: A salta solo si no hay nada que usar delante; junto a una puerta u objeto, lo usa.
- [ ] Recorrer los dos mapas saltando: mesas, cajas junto a barandillas, balcón de la torre, entreplanta y hueco del Sótano. Apuntar cualquier sitio al que se llegue y no se deba, o donde una criatura no alcance.
- [ ] Saltar cerca de una criatura que no te ha visto: la caída la atrae como correr.
- [ ] Debajo de un techo bajo y dentro de los conductos: no se atraviesa nada.

### Escopeta y objetos de Blender (2026-12-31)
Automático: `ShotgunTests`, `ShotgunNoiseLabTests`, `ShotgunNoiseForestTests`, `Phase2SupportItemsTests`; fotos con `HandItemPhotoTests` (BuildLogs/Captures/mano).
- [ ] Buscarla en los dos mapas: hay una, cada partida en otro sitio, y dos parejas de cartuchos (ninguna en Pesadilla).
- [ ] Disparar a cada criatura de cerca: cae 10 s, da tiempo a huir, se levanta y no lleva ningún dardo.
- [ ] El disparo atrae a las criaturas desde la otra punta del mapa, en los dos mapas.
- [ ] **Con dos equipos:** disparar al compañero de frente, por detrás y de lado, contra una pared, en una escalera y junto a una barandilla. En ambos equipos cae hacia el mismo lado, no atraviesa nada, se levanta a los 3 s y no pierde vida.
- [ ] A quien cae se le ve soltar lo que llevaba y puede recogerlo; la linterna no.
- [ ] Recargar parado, andando y con la linterna encendida, en la vista propia y visto por el otro.
- [ ] Con «menos movimiento» y «menos parpadeo», el retroceso, la caída y el fogonazo son suaves.
- [ ] Volumen del disparo de cerca, de lejos y para el que lo recibe.
- [ ] Coger y mirar los doce objetos rehechos, en la mano, en el suelo y en el compañero.
- [ ] Apuntar con la escopeta quieto, andando, corriendo, agachado y mirando arriba y abajo, en la vista propia y visto por el otro, con y sin linterna (`ShotgunAimTests`).
- [ ] Apuntar con el lanzadardos: se ve a través de la mira.
- [ ] Los avisos salen arriba a la derecha y da tiempo a leerlos: analizar rastros, una puerta cerrada, un encargo y un cambio de objetivo. Con alguien hablando, su nombre queda debajo (`HudBlocksTests`, `ScreenCaptureTests.CaptureNotices`).
- [ ] Llevar cada objeto con la linterna en la mano y guardada: el brazo izquierdo y el objeto se ven bien, también andando, corriendo y pegado a una pared.

## 3. Reglas a verificar en fases posteriores (no exhaustivo)
- Solo se entra a la partida desde el lobby (ADR-0005).
- Un jugador desconectado puede volver en 60 s y recupera personaje, rol e inventario si el host sigue activo; pasado ese tiempo, no (T-21).
- Las criaturas no reaccionan al chat de voz (C-06).
- Los espectadores no pueden comunicarse con los vivos (D-16).
- La identificación de una criatura exige dos evidencias independientes (D-17).
- Si cae el host, todos vuelven al lobby sin estados colgados (ADR-0004).
- Ninguna RPC de cliente aplica resultados sin validación del host.
- Las criaturas no reaccionan a pings de interfaz.
- Las criaturas no reciben información que no hayan percibido.
- Residente y Trepador nunca aparecen juntos; nunca más de 2 criaturas; 1 en solitario/dificultad baja.
- La memoria de criaturas se reinicia en cada partida.
- El aviso de emboscada llega a todos los clientes relevantes con latencia simulada.

## 4. Regla
Una compilación correcta no demuestra comportamiento. Ninguna función se declara terminada sin la prueba correspondiente.
