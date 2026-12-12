# Fase 2 — Criatura v1 (Rastreador) y prueba de escalada

> **Estado:** implementada y verificada de forma automática. **No cerrada:** faltan las pruebas manuales de §7.
> **Rama:** `fase-2/rastreador`. Alcance: [`SCOPE.md`](SCOPE.md) §Fases, punto 2.
> Todos los valores de este documento son **parámetros de prototipo**, no decisiones de v1.0.

## 1. Qué hay de nuevo al jugar
1. Unos 40 s después de autorizar la entrada aparece una criatura en el punto más alejado del equipo.
2. Ronda, oye ruidos físicos, huele el rastro y ve. Avisa con un chillido antes de perseguir.
3. Si golpea a alguien, lo **derriba**: queda en el suelo, se arrastra y suelta el fusible si lo llevaba. La criatura se retira un rato.
4. Un compañero lo **reanima** con E y quedándose a su lado 4 s.
5. Si todo el equipo está derribado a la vez, la partida termina: «NADIE HA SALIDO».

El juego nunca dice qué criatura es (D-07).

## 2. Cómo defenderse
| Situación | Qué funciona |
|---|---|
| Te oye | Agacharse; no correr ni abrir puertas cerca |
| Sigue tu rastro | Pisar un charco corta el olor unos 10 s |
| Te ve | Romper la línea de visión; apagar la linterna (encendida se te ve a 1.5 veces más distancia); agacharse |
| Te persigue | Correr (5.2 m/s frente a 4.6 m/s, mientras dure la resistencia), cerrar puertas, meterse en el conducto A–C, donde no cabe |
| Va a golpear | Se alza medio segundo antes: apartarse evita el golpe |

## 3. Sistemas
| Módulo | Contenido |
|---|---|
| `World` | Rastro de olor (`TrailField`), charcos, interfaces `IVitals` / `IPrey`, obstáculos de puertas para la navegación |
| `Players/Vitals` | Derribo, reanimación, latido y arrastre |
| `Creatures.Core` | Sentidos, base de decisiones, agente de red, aparición, Red de Escalada (prueba) |
| `Creatures.Tracker` | Cerebro, animación procedural, sonidos |
| `Missions` | Etapa `Failed` |
| `UI` | Viñeta, aviso de derribo, barra de reanimación, marcadores de compañeros caídos; sensibilidad y volumen en la pausa |

**Reglas respetadas:** la criatura solo recibe `Percepts` (lo visto, oído, olido o tocado). No oye la voz (C-06) ni los pings (C-04). Todo se decide en el host; los clientes reciben posición, estado y acción. `Players`, `World`, `Inventory` y `Missions` no conocen a las criaturas (`ArchitectureTests`).

## 4. Comportamiento
`Rondar → Investigar → Rastrear → Avisar → Perseguir → Golpear → Retirarse`. Con vista perdida, busca alrededor del último punto visto. No guarda nada entre partidas (D-10) ni aprende durante ellas: la adaptación es de la Fase 4.

## 5. Valores provisionales
| Dato | Valor | Archivo |
|---|---:|---|
| Rondar / investigar / rastrear / perseguir | 1.5 / 2.7 / 3.0 / 4.6 m/s | `Data/Creatures/Tracker.asset` |
| Vista · olfato | 13 m · 3.2 m | ídem |
| Aviso · preparación del golpe · retirada | 1.1 · 0.5 · 16 s | ídem |
| Inicio del golpe · alcance real | 2.3 · 2.6 m | ídem |
| Abrir puerta, en calma / persiguiendo | 2.6 / 1.7 s | ídem |
| Reanimar · alcance · protección posterior | 4 s · 2.4 m · 5 s | `VitalsSettings.asset` |
| Rastro de olor · mojado | 40 s · 10 s | `Data/World/TrailSettings.asset` |

## 6. Pruebas ejecutadas (2026-12-12)
| Prueba | Resultado |
|---|---|
| EditMode | 113/113 |
| PlayMode con tarjeta gráfica | 66/66 |
| Compilación para Windows | Correcta, 0 errores |
| 2 procesos, aparición normal | Completada en 58 s, sin encuentros |
| 2 procesos, criatura desde el principio | Completada en 73 s: 2 derribos y 2 reanimaciones, vistos por ambos; unos 240 FPS |
| 6 procesos, criatura desde el principio | Completada por los 6 en 65 s: 2 derribos y 2 reanimaciones; 67–87 FPS por ventana |
| 6 procesos, sin criatura | Completada en 60 s; 70–90 FPS por ventana |
| 1 proceso, criatura desde el principio | Derrota a los 32 s, pantalla final correcta |
| Escalada, 2 procesos | Diferencia de posición: media 2.5 mm, p95 16 mm, máxima 88 mm |

Todo corrió **en un solo equipo**. No cubre latencia, pérdida de paquetes ni equipos distintos. Con 6 ventanas hay tirones puntuales de 0.15–0.40 s, con y sin criatura.

### Repetir una partida automática
```powershell
Builds\Windows\SomethingWaits.exe -autoplay host -players 2 -creaturedelay 1
Builds\Windows\SomethingWaits.exe -autoplay client -players 2
```
`-creaturedelay s` cambia la espera; `-nocreature` la quita; `-climb` abre la prueba de escalada.

## 7. Pruebas manuales pendientes
- [ ] **Miedo y justicia:** ¿se entiende por qué te encuentra? ¿da tiempo a reaccionar al aviso?
- [ ] **Sonido:** ¿se sabe por dónde viene? Pasos, respiración, chillido y latido.
- [ ] **Escapar:** charco, conducto, puerta cerrada y linterna apagada funcionan como dice §2.
- [ ] **Derribo y reanimación** entre dos personas: caer, arrastrarse, reanimar, alejarse a mitad (debe cancelarse).
- [ ] **Portador del fusible derribado:** el fusible cae y otro lo recoge.
- [ ] **Derrota:** caen todos; la pantalla final permite volver al menú y empezar otra partida.
- [ ] **En solitario:** un golpe termina la partida. ¿Es lo que se quiere? Ver §9.
- [ ] **Pausa:** sensibilidad y volumen se aplican y se conservan al reiniciar.
- [ ] **Dos equipos distintos:** la criatura se mueve sin saltos en el cliente.
- [ ] **Prueba de escalada:** menú *SOMETHING WAITS → Abrir prueba de escalada*, Play, crear partida.

F3 (solo el host) muestra qué percibe y decide la criatura.

## 8. Limitaciones
- Modelo, animación y sonidos son procedurales; no sustituyen el trabajo de un artista.
- La partida dura poco si se juega deprisa: un equipo rápido puede salir casi sin ver a la criatura.
- La criatura no salta obstáculos ni entra en el conducto.
- Sin espectadores: quien cae espera a que lo levanten.
- La reconexión de 60 s (T-21) sigue sin implementarse.

## 9. Pendiente de decisión
1. **Solitario:** sin compañeros nadie puede reanimar. ¿Un golpe = derrota, o una segunda oportunidad?
2. **Derribo sin límite de tiempo ni de veces.** ¿Debe haber muerte definitiva? D-08 solo fija que el derribo va antes.
3. **T-19 / ADR-0008:** aprobar o no la Red de Escalada con los datos de la prueba.
