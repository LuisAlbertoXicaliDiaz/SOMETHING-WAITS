# Fase 1 — Prototipo en red

> Rama: `fase-1/prototipo-en-red` · Encargo: handoff 003 · Decisiones: [`DECISIONS.md`](DECISIONS.md)
> Los valores de este documento son **parámetros de prototipo**, no decisiones de v1.0.

## 1. Estado de los hitos

| Hito | Estado | Verificación automática | Verificación manual |
|---|---|---|---|
| 1. Controlador y red | **Implementado** | EditMode 35/35 · PlayMode 4/4 | **Parcial**: 2 jugadores conectan y se ven (usuario, MPPM). Resto de §4 sin confirmar |
| 2. Interacción | **Implementado** | EditMode 42/42 · PlayMode 11/11 | **Hecha**: el usuario confirma que todo funciona (MPPM, 2 jugadores) |
| 3. Inventario | **Implementado, corregido** (§13) | EditMode 51/51 · PlayMode 19/19 (tras la corrección: ver Hito 5) | **Parcial**: funciona (usuario); recoger era difícil → corregido (§10). Los objetos del handoff (§13) están sin probar a mano |
| 4. Linterna y batería | **Implementado, corregido** (§13, §16) | Incluido en la pasada final (§17) | **Parcial**: el usuario confirma que la luz ya se ve. Resto de §12 sin detallar |
| 5. Estímulos (+ corrección 3-4) | **Implementado** | EditMode 81/81 · PlayMode 35/35 | **Pendiente** (§15) |
| 6. Laboratorio | **Implementado**, con arte (§17) | Alcance de todas las zonas | **Pendiente** (§18) |
| 7. Misión y extracción | **Implementado** (§17) | Tests y partidas reales de 2 y 6 procesos | **Pendiente** (§18) |
| 8. Integración y QA | **Implementado** (§17) | EditMode 91/91 · PlayMode 50/50 | **Pendiente** (§18) |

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
| Alcance de interacción (cliente) | 2.8 m (antes 2.5) | Claude Code (provisional) |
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

## 7. Hito 3 — Inventario (4 huecos)

| Módulo | Elementos |
|---|---|
| Inventory | Lógica pura: `InventoryModel` (capacidad configurable, 4 por defecto; ROLES.md prevé roles con menos). Datos: `ItemDefinition`, `ItemCatalog` (id = posición + 1). Red: `PlayerInventory`, `NetworkPickup`, `KeyLock` |
| World | `IServerInteractionHook`: permite que Inventario amplíe una interacción (llaves) sin que World dependa de Inventario. Nuevo motivo `InventoryFull` |
| UI | HUD rediseñado (ver §9) con los 4 huecos |

**Reglas de autoridad:**
- El host guarda el inventario real y lo replica en una lista que solo él escribe.
- Recoger: el host comprueba distancia y hueco libre, añade el objeto y lo retira de la red **en la misma operación**. Un segundo intento sobre el mismo objeto se ignora: no hay duplicados.
- Soltar (G): RPC que solo puede invocar el dueño del inventario (permiso de Netcode + comprobación del remitente). El host crea un objeto de red nuevo en el suelo, delante del jugador (o a sus pies si hay pared).
- Llave: si quien abre la puerta roja lleva la *Llave*, el host quita la cerradura, gasta la llave y abre en la misma acción.
- Los objetos de la escena se retiran de la red sin destruirse y se ocultan en todos los equipos (recomendación de Netcode); los soltados sí se destruyen.
- Test de autoridad (criterio 12): recorre todas las variables replicadas de la escena y del jugador y exige que solo el host pueda escribirlas, salvo `PlayerMotor.crouching` (propuesta T-22).

**Objetos de prototipo** (para probar el sistema; **no** son decisiones de contenido de v1.0):

Objetos de prueba del handoff 003 §1.3 (corregidos en el Hito 5, ver §13):

| Id | Objeto | Tipo | Uso en la Fase 1 |
|---:|---|---|---|
| 1 | Linterna | Linterna | Sin ella en el inventario no hay luz. Usarla la enciende/apaga |
| 2 | Batería | Batería | Cambia la batería de la linterna (3 s) |
| 3 | Llave | Llave | Abre la puerta roja (se gasta) |
| 4 | Fusible | Objetivo | Objeto de misión (se llevará al generador en el Hito 7) |

Cada jugador aparece con **Linterna y una Batería** (handoff §1.4). En la escena hay 5 objetos (llave, 2 baterías, 2 fusibles) delante del punto de aparición, entre dos líneas amarillas: con los 2 iniciales caben 2 más, y el tercero prueba el inventario lleno.

**Controles:** E recoger · 1–4 o rueda elegir hueco · **clic izquierdo usar el objeto elegido** · G soltar el hueco elegido.

**Limitaciones:** el objeto elegido no se ve en la mano ni lo ven los demás; no hay objetos pesados (rol Logística) ni apilado; los objetos soltados no tienen físicas (caen al suelo por rayo).

## 8. Pruebas manuales del Hito 3 (pendientes)

- [ ] A recoge la batería: desaparece del suelo en **las dos** pantallas y aparece en su primer hueco.
- [ ] A y B pulsan E a la vez sobre el mismo objeto: solo uno lo consigue; el objeto no queda en los dos inventarios.
- [ ] Con 4 objetos, el quinto muestra "Inventario lleno" y sigue en el suelo.
- [ ] Elegir hueco con 1–4 y con la rueda; G suelta el objeto delante y el otro jugador lo ve y puede recogerlo.
- [ ] Soltar mirando a una pared: el objeto queda a los pies, no al otro lado.
- [ ] Con la llave, la puerta roja se abre y la llave desaparece del inventario. Sin llave sigue "Cerrada con llave".
- [ ] El cliente (no solo el host) puede recoger, soltar y usar la llave.

## 9. Mejora visual del prototipo (encargo del usuario)

Sin arte final (excluido en la Fase 1); solo legibilidad y ambiente del greybox:

- **HUD:** menú central con título; información de sesión discreta arriba; barra de resistencia fina que solo aparece cuando no está llena (roja al agotarse); inventario de 4 huecos abajo con el elegido resaltado; punto de mira que cambia de color sobre un objeto usable; aviso con tecla **E**; motivo de rechazo en rojo que se desvanece; **Esc** abre una pausa con controles, Reanudar y Salir; **F1** muestra datos de depuración (modo, velocidad, resistencia). Todo escala con la resolución.
- **Escena:** suelo con cuadrícula de 1 m (textura generada) para leer distancias; iluminación de atardecer fría con niebla; colores por tipo de superficie (muros, tabique, túnel, rampa, cajas); marcas amarillas en el suelo delante de puertas, túnel y zona de objetos; fondo de cámara del color de la niebla.

## 10. Corrección tras la prueba del Hito 3

**Problema (usuario):** recoger objetos era muy difícil aunque se apuntara al centro. El título del menú salía recortado.

**Causa:** al mirar hacia abajo, el rayo de interacción chocaba con la cápsula del propio jugador (a ~4 cm de los ojos) y no llegaba al objeto. Además, el objeto en el suelo era un blanco pequeño (0.45 × 0.3 m).

**Corrección:**
- El rayo ignora siempre los colliders del propio jugador (los de otros jugadores sí bloquean).
- Cada objeto recogible tiene una zona de detección invisible de 0.45 m de radio (trigger: no bloquea el paso).
- Ayuda al apuntado: si el rayo exacto no toca nada usable, un rayo grueso (0.25 m) elige el objeto más centrado en la vista, solo si hay línea de visión directa (no atraviesa paredes).
- Alcance del cliente 2.8 m; el host sigue validando la distancia real (2.5 m + 0.75 m de margen desde el centro del jugador).
- Menú: panel más ancho y título que reduce su tamaño hasta caber.

**Tests nuevos:** detectar el objeto apuntando encima, a 0.35 m y a 0.6 m al lado; no detectarlo a 1.5 m; no detectarlo con una pared delante.

## 11. Hito 4 — Linterna y batería

| Módulo | Elementos |
|---|---|
| Players | Lógica pura: `FlashlightModel`. Datos: `FlashlightSettings`. Red: `PlayerFlashlight`. `PlayerMotor` replica ahora la inclinación de la mirada (`aimPitch`) |
| World | `IRechargeable` (equipo recargable) y `PlayerFeedback` (mensajes breves al jugador local) |
| Inventory | `PlayerInventory.RequestUseBattery` / `ServerUseBattery` |
| UI | Indicador de linterna abajo a la derecha (5 segmentos, %, baterías de repuesto) y mensajes |

**Autoridad:**
- El host decide si la linterna está encendida y cuánta batería queda; la carga se replica 4 veces por segundo. Cada equipo solo dibuja la luz a partir de ese estado.
- F (encender/apagar) y R (cambiar batería) son RPC que solo puede invocar el dueño.
- El cono de luz lógico (`TryGetLightCone`) es igual en todos los equipos; lo consultará el futuro `LightService` (ADR-0009, **propuesta**) para Observador, Trepador y Residente. No se ha implementado `LightService`.
- **Ampliación de T-22 (pendiente de aprobación):** la inclinación de la mirada la escribe el propietario, igual que su posición, para que los demás vean hacia dónde apunta su cabeza y su linterna. El test de autoridad la admite junto al agachado.

**Comportamiento:**
- Empieza apagada y llena. Solo gasta encendida.
- Por debajo del 20 % la luz se debilita (hasta el 45 %); por debajo del 8 % parpadea; a 0 se apaga sola y no se enciende ("Sin batería: pulsa R para cambiarla").
- R (o usar la Batería) gasta una batería **al empezar** y tarda 3 s; durante el cambio la linterna está apagada y no se enciende; al terminar queda al 100 %. Con la linterna casi llena (≥ 99 %) no gasta la batería ("La linterna ya está cargada"); sin baterías avisa ("No tienes baterías"). *(Corregido en el Hito 5; antes era instantáneo.)*
- Solo funciona si el jugador lleva el objeto Linterna: al soltarla se apaga, y si se suelta durante un cambio de batería, el cambio se cancela y la batería se pierde.
- Todas las linternas proyectan sombras (la propia suaves, las ajenas duras) para que la luz no atraviese paredes. Falta medir el coste con 6 jugadores.

**Parámetros de prototipo** (`Data/Players/FlashlightSettings_Prototype.asset`):

| Parámetro | Valor | Origen |
|---|---:|---|
| Duración de una batería | 360 s (6 min) | Handoff 003 (corregido; antes 240 s por error, §13) |
| Tiempo de cambio de batería | 3 s | Handoff 003 |
| Baterías de repuesto al aparecer | 1 | Handoff 003 |
| Umbral bajo / crítico | 20 % / 8 % | Claude Code (provisional) |
| Intensidad mínima antes de apagarse | 45 % | Claude Code (provisional) |
| Recarga por batería | 100 % | Claude Code (provisional) |
| Alcance / ángulo / intensidad | 24 m / 65° / 120 (antes 18 m / 55° / 8, §16) | Claude Code (provisional) |
| Distancia de plena potencia | 8 m (más cerca, el foco baja para no quemar la imagen) | Claude Code (provisional) |

**Escena:** la sala del norte (tras las tres puertas) tiene techo y la luz ambiente es más baja: bajo techo está a oscuras y hace falta la linterna. Al aire libre ilumina el sol de atardecer.

**Limitaciones:** la linterna no se ve como objeto en la mano (solo el haz). La carga pertenece al jugador, no al objeto: si alguien suelta su linterna y otro la recoge, el segundo usa su propia carga (simplificación de prototipo); el papel de la luz con las criaturas llegará con `LightService` (fuera de la Fase 1).

## 12. Pruebas manuales del Hito 4 (pendientes)

- [ ] F enciende y apaga la linterna; el otro jugador ve tu haz y oye el clic.
- [ ] El haz del otro jugador sube y baja cuando mira arriba y abajo.
- [ ] La sala del norte está oscura y se recorre bien con la linterna.
- [ ] La barra baja con la linterna encendida y se queda quieta apagada.
- [ ] Con la batería inicial, R (o clic con la Batería elegida) apaga la linterna, muestra "Cambiando batería..." 3 s y la deja al 100 %; la batería desaparece al empezar. Sin baterías aparece el aviso.
- [ ] Soltar la linterna (G con el hueco 1): el haz se apaga, el indicador desaparece y F dice "No llevas la linterna". Recogerla la devuelve.
- [ ] (Opcional, largo) Dejarla encendida hasta el final: se atenúa, parpadea y se apaga.
- [ ] Repetir desde el cliente.

## 13. Desviación de los Hitos 3 y 4 y su corrección

**Qué pasó:** tras una compactación del contexto, Claude Code perdió los valores exactos del handoff 003 e implementó los Hitos 3 y 4 con valores propios. Se detectó al preparar el Hito 5 y se corrigió antes de continuar. Para evitar que se repita, el encargo completo está guardado literalmente en `Docs/handoff/PROMPT_CHATGPT_003.md`.

| Aspecto | Implementado por error | Handoff 003 | Estado |
|---|---|---|---|
| Objetos de prueba | Llave roja, Batería, Muestra | Linterna, Batería, Llave, Fusible | Corregido |
| Linterna como objeto | No existía | Objeto del inventario | Corregido: sin ella no hay luz |
| Utilizar objeto | No existía | Función del inventario | Corregido: clic izquierdo |
| Duración de la batería | 240 s | 6 min (360 s) | Corregido |
| Batería de repuesto inicial | Ninguna | Una | Corregido |
| Recarga | Instantánea | 3 s | Corregido |

Los ids de red cambian (Linterna 1, Batería 2, Llave 3, Fusible 4). Los assets de prototipo se regeneran con el builder.

## 14. Hito 5 — Estímulos de ruido

| Módulo | Elementos |
|---|---|
| World/Stimuli | `StimulusType`, `Stimulus` (secuencia, tipo, intensidad, posición, jugador responsable, tiempo), `StimulusSettings` (tabla 0–100), `StimulusLog` (registro circular con consultas por radio y tiempo), `IStimulusAttenuation` + `NoAttenuation` + `LinearDistanceAttenuation`, `StimulusService`, `IStealthMovement` |
| World/Interaction | Emisores en `NetworkDoor` (lenta/rápida), `NetworkSwitch`, `NetworkGenerator`; nuevo `NetworkNoiseMaker` (panel metálico) |
| Inventory | Recoger y soltar emiten estímulo |
| Players/Noise | `FootstepClassifier` (lógica pura) y `PlayerNoiseEmitter` (pasos, solo en el host) |
| DebugTools | `StimulusDebugOverlay` (F2) |

**Reglas:**
- Solo el host registra estímulos. `StimulusService.TryEmit` no hace nada en un cliente, y las acciones lo llaman **después** de validarlas, así que un cliente no puede inventar ruido.
- Pasos: el host los deduce de lo que **observa** (velocidad de la posición replicada y estado de agachado), no de lo que declara el cliente. Ir agachado más rápido de lo permitido cuenta como caminar o correr.
- Puerta: si quien la mueve va agachado, gira despacio (1.4 s) y suena más bajo → *puerta lenta* (8); si no → *puerta rápida* (20). El estado se replica para que todos vean el mismo giro.
- **No hay estímulos de voz, pings ni frases rápidas** (C-04, C-06, handoff). Un test comprueba que esos tipos no existen.
- **No está conectado con criaturas.** Para el futuro quedan: el registro consultable por radio y tiempo, y la regla de atenuación intercambiable (`IStimulusAttenuation`), donde irán distancia, obstáculos y percepción por criatura.

**Intensidades** (`Data/World/StimulusSettings_Prototype.asset`, configurables):

| Acción | Intensidad | Origen |
|---|---:|---|
| Caminar | 10 | Handoff 003 |
| Agacharse | 3 | Handoff 003 |
| Correr | 25 | Handoff 003 |
| Abrir puerta lentamente | 8 | Handoff 003 |
| Abrir puerta rápidamente | 20 | Handoff 003 |
| Recoger objeto | 5 | Handoff 003 |
| Golpear estructura | 35 | Handoff 003 |
| Activar maquinaria | 45 | Handoff 003 |
| Soltar objeto | 5 | Claude Code (provisional, fuera de la tabla) |
| Interruptor | 6 | Claude Code (provisional, fuera de la tabla) |
| Intervalo de pasos caminar / correr / agachado | 0.5 / 0.35 / 0.8 s | Claude Code (provisional) |
| Velocidad mínima para pasos | 0.5 m/s | Claude Code (provisional) |
| Regla de distancia provisional | alcance = intensidad × 0.6 m (caminar 6 m, correr 15 m, maquinaria 27 m) | Claude Code (provisional; solo depuración) |
| Registro | últimos 256 estímulos | Claude Code (provisional) |

**Depuración (F2, solo en el host):** lista de los últimos 12 estímulos (antigüedad, tipo, intensidad, jugador) y marcas en pantalla en su origen durante 3 s con el alcance de la regla provisional. En la vista de escena del Editor, esferas con ese alcance.

**Escena:** panel metálico gris en el tabique (x = −12) que se golpea con E.

**Otros cambios:** el `CharacterController` del jugador usa `minMoveDistance = 0`. Con el valor por defecto (1 mm), si un frame dura muy poco el desplazamiento agachado no llega al mínimo y el jugador no se mueve. Lo detectó el test de pasos.

**Limitaciones:** los estímulos no tienen sonido propio nuevo (se usan los sonidos existentes); no hay obstáculos en la regla de distancia; los pasos no distinguen superficies.

## 15. Pruebas manuales del Hito 5 y de la corrección (pendientes)

- [ ] El inventario empieza con Linterna (hueco 1) y Batería (hueco 2), en host y cliente.
- [ ] Clic izquierdo con la Linterna elegida la enciende y apaga; con la Llave o el Fusible aparece una pista.
- [ ] En el host, F2 muestra la lista. Caminar, correr y agacharse generan *Caminar 10*, *Correr 25* y *Agachado 3*; quieto no genera nada.
- [ ] Los pasos del **cliente** aparecen en el F2 del host con su número de cliente.
- [ ] Abrir la puerta normal de pie → *Puerta rápida 20*; agachado → *Puerta lenta 8*, y el giro es más lento en las dos pantallas.
- [ ] Recoger → *Recoger 5*; soltar → *Soltar 5*; generador → *Maquinaria 45*; panel metálico → *Golpe estructura 35*; interruptor → *Interruptor 6*.
- [ ] Hablar por un chat de voz externo o pulsar teclas no relacionadas no genera estímulos.
- [ ] En el cliente, F2 indica que solo está disponible en el host.

## 16. Corrección tras la prueba del Hito 4: la luz se ve poco

**Problema (usuario):** la linterna alumbra, pero el otro jugador no ve la luz; además, la diferencia entre encendida y apagada es mínima.

**Causa:**
- La luz sí se replicaba, pero un foco solo ilumina superficies. La linterna ajena no tenía lente ni haz visible, así que de frente o de lado no se veía nada.
- La niebla gris azulada, el ambiente y los reflejos de entorno aclaraban los interiores sin necesidad de linterna, y el foco era débil a distancia.

**Corrección:**
- `FlashlightVisuals`: los demás jugadores ven el cuerpo de la linterna, la lente encendida, un halo al mirarla de frente y el haz en el aire (se acorta al chocar con una pared). El propietario no lo ve para que no tape su cámara. Solo presentación: lee el estado que replica el host.
- Foco más potente, que se adapta al apuntar de cerca; mapeo de tonos neutro y resplandor suave (`PostProcess_Prototype`).
- Ambiente, niebla y luz exterior más oscuros; sin reflejos de entorno.

**Medición** (brillo medio, 0–255, que gana el 5 % de píxeles que más cambian al encender):

| Situación | Antes | Después |
|---|---:|---:|
| Linterna ajena de frente, a 6 m | 0.5 | 43.3 |
| Linterna ajena de lado | 2.4 | 85.3 |
| Linterna ajena sobre una pared | 25.4 | 125.0 |
| Linterna propia en la sala del norte | 4.3 | 88.3 |
| Linterna propia ante el túnel | 163.8 (quemada) | 152.7 |

**Tests nuevos:** `FlashlightVisualTests` (5) renderiza y mide estos casos. Necesitan tarjeta gráfica: `-Platform PlayMode -Graphics`; sin ella se omiten. El jugador ajeno se **simula** dentro del host; la vista desde un cliente real queda por confirmar a mano.

**Por confirmar con 2 jugadores:**
- [ ] El host ve la linterna del cliente y el cliente la del host: de frente, de lado y por detrás (la mancha en la pared).
- [ ] La sala del norte y el túnel están oscuros sin linterna y se recorren bien con ella.
- [ ] El exterior, sin linterna, permite orientarse.

## 17. Hitos 6, 7 y 8 — Laboratorio, misión y QA

Informe completo: [`REPORT_CHATGPT_003.md`](handoff/REPORT_CHATGPT_003.md).

**Escena:** `Assets/_Project/Scenes/Lab_01.unity`, primera del build. `Proto_NetworkTest` sigue como sala de pruebas.

**Arte (ampliación autorizada por el usuario; el handoff la excluía).** Texturas, modelos y animaciones originales generados por código: `Tools/generate-textures.py` y `Code/DebugTools/Editor/Art/`. No cierra P-03 ni P-04. La escena y los modelos se regeneran con *SOMETHING WAITS → Prototipo → Regenerar assets*: los cambios a mano se pierden.

| Parámetro de prototipo (Claude Code, provisional) | Valor |
|---|---:|
| Llegada del ascensor | 8 s |
| Espera con todos dentro | 3 s |
| Altura del conducto / del casco agachado | 1.25 m / 1.12 m |

**Partida automática con procesos reales** (solo compilación de desarrollo):

```powershell
Builds\Windows\SomethingWaits.exe -autoplay host -players 2
Builds\Windows\SomethingWaits.exe -autoplay client -players 2
```

Escribe `[AUTOPLAY]` en el registro y termina con código 0 si completa la misión.

## 18. Pruebas manuales de cierre (pendientes)

Preparación: menú *SOMETHING WAITS → Abrir laboratorio (Lab_01)* con Multiplayer Play Mode, o dos ventanas de `Builds/Windows/SomethingWaits.exe`. Uno crea la partida y el otro se une.

1. [ ] La consola no muestra errores al abrir `Lab_01` y pulsar Play.
2. [ ] Caminar, correr y agacharse se sienten bien; el compañero se ve animado en los tres casos.
3. [ ] **Misión con dos personas:** consola de entrada → fusible en el despacho del laboratorio → colocarlo en el generador → arrancarlo → cruzar contención → consola de extracción → los dos en el ascensor → pantalla final.
4. [ ] El objetivo en pantalla es el mismo en los dos jugadores.
5. [ ] Al arrancar el generador se encienden las luces y se puede abrir contención.
6. [ ] Con uno solo dentro del ascensor, no se va.
7. [ ] Soltar el fusible (G) a medio camino: el compañero puede recogerlo y no se duplica.
8. [ ] El cliente sale mientras lleva el fusible: queda en el suelo.
9. [ ] Conducto agachado entre la entrada y el laboratorio; llave y atajo del almacén al generador.
10. [ ] Linterna: R cambia la batería (3 s) y vuelve al 100 %.
11. [ ] En el host, F2 muestra los ruidos: caminar 10, correr 25, agachado 3.
12. [ ] Al terminar, «Volver al menú» permite crear otra partida desde cero.
13. [ ] (Opcional) 5–6 ventanas del juego compilado, y dos equipos distintos por red local.
