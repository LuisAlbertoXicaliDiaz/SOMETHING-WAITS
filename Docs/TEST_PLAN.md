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
3. Alumbrarlo mientras acecha: cierra los ojos y se va; se oyen las uñas.
4. Acercarse a la celda: la primera vez gruñe y no ataca. Dentro no muerde nunca.
5. Abrir el candado manteniendo pulsado, con teclado y con mando; coger la credencial y leer el diario.
6. Oír ladrido, gruñido, rugido, aullido de cerca y de lejos, y el susto de la captura.
7. FPS en los corrales con Dogdi delante (el pelo es recorte por transparencia).
8. A oscuras se le ven los ojos **y la sonrisa** en rojo; al alumbrarlo o bajo una lámpara encendida, los dientes dejan de brillar.
9. Dos personas a su vista: sigue detrás de aquella a la que le ladró, no cambia a mitad de la carrera.
10. Quien lleva la llave de la celda cae o se desconecta: la llave queda en el suelo y otra persona puede cogerla.
11. «Crear partida», laboratorio: sale The Hound con su foto y «Leer historia», pero no se puede marcar; en el bosque no sale. Con ratón y con mando.

Con dos equipos:
1. Los mismos ojos, en el mismo sitio, en las dos pantallas.
2. Uno abre el candado y el otro lo ve abierto; la llave se gasta para los dos.
3. Persigue a uno: el otro lo ve y lo oye igual.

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
