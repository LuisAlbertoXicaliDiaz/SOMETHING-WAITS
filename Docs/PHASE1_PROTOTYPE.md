# Fase 1 — Prototipo en red

> Rama: `fase-1/prototipo-en-red` · Encargo: handoff 003 · Decisiones: [`DECISIONS.md`](DECISIONS.md)
> Los valores de este documento son **parámetros de prototipo**, no decisiones de v1.0.

## 1. Estado de los hitos

| Hito | Estado | Verificación automática | Verificación manual |
|---|---|---|---|
| 1. Controlador y red | **Implementado** | EditMode 35/35 · PlayMode 4/4 | **Parcial**: 2 jugadores conectan y se ven (usuario, MPPM). Resto de §4 sin confirmar |
| 2. Interacción | **Implementado** | EditMode 42/42 · PlayMode 11/11 | **Pendiente** (§6) |
| 3. Inventario | Pendiente | — | — |
| 4. Linterna y batería | Pendiente | — | — |
| 5. Estímulos | Pendiente | — | — |
| 6. Greybox | Pendiente | — | — |
| 7. Misión y extracción | Pendiente | — | — |
| 8. Integración y QA | Pendiente | — | — |

## 2. Parámetros de prototipo

Fuente: `Assets/_Project/Data/Players/MovementSettings_Prototype.asset` (editable en el Inspector sin tocar código).

| Parámetro | Valor | Origen |
|---|---:|---|
| Caminar | 3.2 m/s | Handoff 003 |
| Correr | 5.2 m/s | Handoff 003 |
| Agachado | 1.8 m/s | Handoff 003 |
| Resistencia corriendo | 7 s | Handoff 003 |
| Recuperación completa | 8 s | Handoff 003 |
| Umbral para volver a correr tras agotarse | 20 % | Claude Code (provisional) |
| Aceleración | 14 m/s² | Claude Code (provisional) |
| Altura de pie / agachado | 1.8 m / 1.1 m | Claude Code (provisional) |
| Transición de altura | 0.15 s | Claude Code (provisional) |
| Sensibilidad de cámara | 0.08 °/unidad | Claude Code (provisional) |
| Inclinación máxima de cámara | ±80° | Claude Code (provisional) |
| Tolerancia de velocidad en el host | ×1.35 + 0.35 m | Claude Code (provisional) |
| Intervalo de validación del host | 0.25 s | Claude Code (provisional) |

Cámara: sin balanceo de cabeza ni inclinaciones, FOV 70°, para comodidad.

## 3. Arquitectura del Hito 1

| Módulo | Elementos |
|---|---|
| Net | `ConnectionRules` (máx. 6, sin incorporación tardía), `PlayerSlotAllocator`, `SpawnPointProvider` (contrato), `SessionService` (host/cliente, aprobación, fin de sesión si cae el host) |
| World | `SpawnPointSet`, `OverviewCamera` |
| Players | Lógica pura: `StaminaModel`, `MovementModel`, `MovementValidator`. Componentes: `PlayerInputReader`, `PlayerMotor`, `PlayerCameraRig`, `PlayerIdentity`, `ServerMovementGuard`. Datos: `MovementSettings` |
| UI | `ConnectionMenu` (IMGUI provisional: crear/unirse, HUD de resistencia) |
| DebugTools.Editor | `PrototypeAssetBuilder`: genera prefab del jugador y escena `Proto_NetworkTest` |

**Autoridad del movimiento (propuesta T-22, pendiente de aprobación):** el propietario mueve su personaje (`NetworkTransform` en modo *Owner*) y el host valida la velocidad cada 0.25 s; si es imposible, ordena volver a la última posición válida. El resto de estados (puertas, objetos, misión) serán autoritativos del host.

Assets generados (no editar a mano; se regeneran con *SOMETHING WAITS → Prototipo → Regenerar assets*):
- `Assets/_Project/Prefabs/Players/Player.prefab`
- `Assets/_Project/Scenes/Proto_NetworkTest.unity` (primera escena del build)
- `Assets/_Project/Data/Players/MovementSettings_Prototype.asset` (se crea una vez; no se sobrescribe)

## 4. Pruebas manuales del Hito 1 (pendientes)

1. Abrir el proyecto en Unity 6000.6.2f1 y comprobar que la consola no muestra errores.
2. Abrir `Assets/_Project/Scenes/Proto_NetworkTest.unity`.
3. Activar un segundo jugador: *Window → Multiplayer → Multiplayer Play Mode* y marcar *Player 2*.
4. Pulsar Play. En el editor principal: **Crear partida (host)**. En la ventana de Player 2: **Unirse (cliente)** con `127.0.0.1` y puerto `7777`.
5. Comprobar:
   - [ ] Cada jugador ve su propia cámara y ve al otro como una cápsula de otro color con visor.
   - [ ] Caminar (WASD), correr (Shift) y agacharse (C) se sienten correctos; la barra de resistencia baja al correr y se recupera.
   - [ ] Al agotarse no se puede correr hasta recuperar algo de resistencia.
   - [ ] El túnel bajo solo se cruza agachado y no se puede levantar dentro.
   - [ ] El movimiento y el giro del otro jugador se ven fluidos en ambas ventanas, también en la rampa.
   - [ ] Al agacharse, el otro jugador lo ve más bajo.
   - [ ] Al pulsar Esc se libera el cursor; **Salir** en el host cierra la sesión del cliente, que vuelve al menú con un mensaje.
6. Opcional: probar con 3–4 jugadores en MPPM. Para 5–6 hacen falta builds independientes.

## 5. Hito 2 — Interacción

**Flujo:** el jugador local apunta (rayo desde la cámara, 2.5 m) → pulsa **E** → `RequestInteract()` envía un RPC al host → el host valida y, si procede, cambia una `NetworkVariable` que solo él puede escribir → todos los equipos ven el cambio. Si el host rechaza, solo el que lo pidió recibe el motivo en pantalla.

| Módulo | Elementos |
|---|---|
| World | Lógica pura: `InteractionRules`, `InteractionResult`/`InteractionText`. Red: `NetworkInteractable` (base), `NetworkDoor`, `NetworkSwitch`, `NetworkGenerator`. Energía: `IPowerSource`, `PoweredLights`. Audio provisional: `ProceduralSounds` |
| Players | `PlayerInteractor` (solo propietario). `ServerMovementGuard.ServerAcceptTeleport` para desplazamientos legítimos ordenados por el host |
| UI | Punto de mira, aviso "[E] acción" y motivo de rechazo (2 s) |

**Validación en el host (orden):** distancia → enfriamiento → cerradura → energía → regla propia del objeto (p. ej. puerta bloqueada). La distancia va primero para no revelar desde lejos si algo está cerrado.

**Objetos de la escena de prueba** (tabique en z = 16, al fondo):

| Objeto | Comportamiento |
|---|---|
| Puerta normal (x = −4, madera) | Abre/cierra. No se cierra si hay un jugador en el umbral |
| Puerta con llave (x = 0, roja) | Rechaza con "Cerrada con llave". La abrirán llaves/misión (Hitos 3 y 7) |
| Puerta con energía (x = 4, azul) | Rechaza con "Sin energía" hasta que el generador esté en marcha; luz encima |
| Generador (x = 10, z = 13, verde) | Apagado → arrancando (3 s) → en marcha (zumbido, indicador encendido). Se puede apagar |
| Interruptor (x = −8, en el tabique) | Enciende/apaga la lámpara de encima |

**Parámetros de prototipo:**

| Parámetro | Valor | Origen |
|---|---:|---|
| Alcance de interacción (cliente) | 2.5 m | Claude Code (provisional) |
| Margen del host sobre el alcance | +0.75 m | Claude Code (provisional) |
| Enfriamiento por objeto | 0.35 s | Claude Code (provisional) |
| Arranque del generador | 3 s | Claude Code (provisional) |
| Giro de puerta | 100° en 0.6 s | Claude Code (provisional) |

**Limitaciones conocidas:** sin comprobación de línea de visión en el host (solo distancia); la hoja de la puerta al abrirse no empuja a los jugadores; los sonidos son tonos generados por código, provisionales. Recoger/soltar objetos va en el Hito 3. El ruido que generan estas acciones para las criaturas se conectará en el Hito 5 mediante el evento `NetworkInteractable.ServerInteracted`.

**Nota técnica:** los `NetworkObject` colocados en escena necesitan un identificador que Netcode calcula al guardar; el generador de assets lo fuerza y un test EditMode comprueba que existe y no se repite.

## 6. Pruebas manuales del Hito 2 (pendientes)

Con host y Player 2 conectados como en §4, id al tabique del fondo (al norte del punto de aparición):

- [ ] Al mirar una puerta, el interruptor o el generador aparece "[E] …" bajo el punto de mira.
- [ ] El jugador A abre la puerta normal: B la ve abrirse y oye el golpe. Lo mismo al revés (cliente → host).
- [ ] Con B en el umbral, A intenta cerrar: aparece "Algo bloquea el paso" solo en la pantalla de A.
- [ ] La puerta roja muestra "Cerrada con llave" al intentarlo.
- [ ] La puerta azul muestra "Sin energía". Tras arrancar el generador (3 s, zumbido) se enciende su luz y se abre.
- [ ] El interruptor enciende/apaga la lámpara y ambos jugadores la ven igual.
- [ ] Pulsar E a la vez sobre la misma puerta no la deja en estados distintos en cada pantalla.
