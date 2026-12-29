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
