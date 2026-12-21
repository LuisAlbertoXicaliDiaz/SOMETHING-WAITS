# Fase 2 — Criatura v1 (Rastreador) y prueba de escalada

> **Estado:** implementada y verificada de forma automática. **No cerrada:** faltan las pruebas manuales de §7.
> **Rama:** `fase-2/rastreador`. Alcance: [`SCOPE.md`](SCOPE.md) §Fases, punto 2.
> Todos los valores de este documento son **parámetros de prototipo**, no decisiones de v1.0.

## 1. Qué hay de nuevo al jugar
1. Unos 25 s después de autorizar la entrada aparece una criatura en el punto más alejado del equipo.
2. Ronda, oye ruidos físicos, huele el rastro y ve. Avisa con un chillido antes de perseguir.
3. Si golpea a alguien, lo **derriba**: queda en el suelo, se arrastra y suelta el fusible si lo llevaba. La criatura se retira un rato.
4. Un compañero lo **reanima** con E y quedándose a su lado 4 s.
5. Si todo el equipo está derribado a la vez, la partida termina: «NADIE HA SALIDO». En solitario te levantas solo **una vez** (D-18).
6. Tras arrancar el generador hay que poner en marcha **tres sistemas** repartidos por el nivel antes de llamar al ascensor.

7. Hay **dos plantas**. Arriba: recepción, quirófano, depósito, observación, nido y dirección (cerrada con la misma llave). Se sube por la escalera sur (desde la entrada) o la este (desde el archivo); la criatura también.
8. **Los objetos cambian de sitio en cada partida**: llave, fusible y baterías se reparten entre 132 sitios de 18 zonas. Nunca dos en la misma zona, nunca la llave tras la puerta que abre ni el fusible junto al generador.
9. **El Huésped**: una aparición que te mira. No hace daño (§4b).

El juego nunca dice qué criatura es (D-07).

## 2. Cómo defenderse
| Situación | Qué funciona |
|---|---|
| Te oye | Agacharse; no correr ni abrir puertas cerca |
| Sigue tu rastro | Pisar un charco corta el olor unos 10 s |
| Te ve | Romper la línea de visión; apagar la linterna (encendida se te ve a 1.5 veces más distancia); agacharse |
| Te persigue | Correr (5.2 m/s frente a 4.6 m/s, mientras dure la resistencia), cerrar puertas, meterse en el conducto A–C: cabe, pero dentro repta despacio (desde el 2026-12-15, antes era un refugio) |
| Va a por ti y hay cerca un escondite | Taquillas, contenedores y catres: si te ve entrar o ve tu luz, te saca. Si no, puede revisar y acertar o no, según la dificultad (D-21) |
| Va a golpear | Se alza medio segundo antes: apartarse evita el golpe |
| Se encoge a unos metros | Va a saltar: muévete de lado. Si falla, queda vendida 2 s |
| Registra un escondite contigo dentro | Apaga la linterna: la luz que se escapa te delata |
| Se apagan las luces cerca | La ha provocado ella; no dura |
| Se oye algo en una rejilla | Va a salir por ahí en unos 2 s |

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
`Rondar → Investigar → Rastrear → Avisar → Perseguir → Golpear → Retirarse`. Con vista perdida, busca alrededor del último punto visto. No guarda nada entre partidas (D-10).

**Habilidades:** acecha en silencio cuando no la miras; salta; registra escondites cercanos a donde te perdió; viaja por los conductos entre 16 rejillas; ahoga las luces; nota que la alumbran. **Aprende durante la partida:** sube hasta 3 niveles con el tiempo y cada vez que te escapas (más velocidad, más acecho, más registros).

## 4b. El Huésped (nombre provisional)
Una figura altísima con bata, pelo mojado y la boca llena de agujas. Los dibujos de los pacientes lo llaman «mi amigo».
- Se asoma a puertas abiertas o se planta en un pasillo. Ladea la cabeza, sonríe, y si apartas la vista **se acerca**. Desaparece si vas hacia él o lo miras demasiado.
- **No caza, no hace daño y no es una segunda criatura activa** (D-06). Cada jugador ve el suyo: no se envía por la red y no altera la partida.
- Referencia pedida por el usuario: «The Hob» (corto de YouTube del canal *Clipped*) y el *hob* del folclore inglés, el espíritu que se instala en una casa. Diseño, modelo, texturas, sonidos e historia son propios.
- Código: `Creatures/Guest`; modelo: `GuestFactory`.

## 5. Valores provisionales
| Dato | Valor | Archivo |
|---|---:|---|
| Rondar / investigar / rastrear / perseguir | 1.5 / 2.7 / 3.0 / 4.6 m/s | `Data/Creatures/Tracker.asset` |
| Vista · olfato | 13 m · 3.2 m | ídem |
| Aviso · preparación del golpe · retirada | 1.1 · 0.5 · 16 s | ídem |
| Inicio del golpe · alcance real | 2.3 · 2.6 m | ídem |
| Abrir puerta, en calma / persiguiendo / retirándose | 2.6 / 1.7 / 0.6 s | ídem |
| Ver entrar en un escondite · recordarlo | 0.8 · 14 s | `CreatureDefinition` |
| Segunda oportunidad en solitario | 5 s, una vez | `VitalsSettings` |
| Duración de la linterna | 150 s (antes 360) | `FlashlightSettings_Prototype.asset` |
| Baterías por el mapa | 3, repartidas en dos plantas | `Lab_01` |
| Acecho: velocidad · empieza · acaba | 1.9 m/s · 8.5 m · 5 m | `TrackerDefinition` |
| Salto: alcance · preparación · espera | 3.6–6.2 m · 0.6 s · 9 s | ídem |
| Encontrarte escondido a oscuras | 10 %, +18 % por escape, máximo 65 % | ídem |
| Conductos · apagón (espera entre usos) | 55 s · 60 s | ídem |
| Nivel: cada cuánto · máximo · velocidad extra | 170 s · 3 · 0.13 m/s por nivel | ídem |
| El Huésped: primera vez · entre apariciones | 75 s · 40–95 s | `GuestApparition` |
| Entrar en un escondite · ser sacado | 0.95 · 0.28 s | `HidingSpot` |
| Reanimar · alcance · protección posterior | 4 s · 2.4 m · 5 s | `VitalsSettings.asset` |
| Rastro de olor · mojado | 40 s · 10 s | `Data/World/TrailSettings.asset` |

## 6. Pruebas ejecutadas (2026-12-12)
**Última entrega** (dos plantas, reparto al azar, habilidades, El Huésped, sonido suave): EditMode 122/122; PlayMode sin gráfica 72/72 (16 omitidas); PlayMode con gráfica 87/87 (1 omitida); menú y HUD con ventana 1/1. Sin ejecutable: **no se ha repetido ninguna partida con varios procesos.**

**Tras la ampliación** (nivel, escondites, susto, menú): EditMode 113/113; PlayMode con tarjeta gráfica 75/75; capturas de menú, escondites y susto con el editor en ventana, 1/1. No se ha generado ningún ejecutable, así que **no se ha repetido ninguna partida con varios procesos**: la tabla siguiente es de la versión anterior, más pequeña.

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
- [ ] **Sonido:** pisadas, criatura y música tensan sin molestar; la criatura solo se oye cerca.
- [ ] **El Huésped:** ¿asusta? ¿aparece demasiado o demasiado poco?
- [ ] **Dificultad:** salto, registro de escondites y conductos, ¿justos o injustos?
- [ ] **Planta alta:** luz suficiente con y sin energía; rendimiento con ambas plantas.
- [ ] **Dos jugadores:** los objetos repartidos están en el mismo sitio para ambos; la animación de esconderse se ve desde fuera.
- [ ] **Miedo y justicia:** ¿se entiende por qué te encuentra? ¿da tiempo a reaccionar al aviso?
- [ ] **Sonido:** ¿se sabe por dónde viene? Pasos, respiración, chillido y latido.
- [ ] **Escapar:** charco, conducto, puerta cerrada y linterna apagada funcionan como dice §2.
- [ ] **Derribo y reanimación** entre dos personas: caer, arrastrarse, reanimar, alejarse a mitad (debe cancelarse).
- [ ] **Portador del fusible derribado:** el fusible cae y otro lo recoge.
- [ ] **Derrota:** caen todos; la pantalla final permite volver al menú y empezar otra partida.
- [ ] **En solitario:** el primer golpe te deja levantarte; el segundo termina la partida.
- [ ] **Escondites con dos personas:** el compañero deja de verte al entrar, te ve salir, y dos no caben en el mismo.
- [ ] **Susto:** solo lo ve quien es golpeado. ¿Asusta? ¿El volumen es fuerte sin molestar?
- [ ] **Ritmo:** ¿la partida dura lo suficiente? ¿150 s de linterna y 2 baterías son pocas?
- [ ] **Gráficos:** cada opción se nota y se conserva al volver a entrar.
- [ ] **Pausa:** sensibilidad y volumen se aplican y se conservan al reiniciar.
- [ ] **Dos equipos distintos:** la criatura se mueve sin saltos en el cliente.
- [ ] **Prueba de escalada:** menú *SOMETHING WAITS → Abrir prueba de escalada*, Play, crear partida.

F3 (solo el host) muestra qué percibe y decide la criatura.

## 8. Limitaciones
- Modelo, animación y sonidos son procedurales; no sustituyen el trabajo de un artista.
- Desde el 2026-12-15 (petición del usuario) todas las criaturas te siguen por los conductos agachados, reptando a algo más de la mitad de su velocidad; el Rastreador, si te pierde junto a uno, va a vigilar la otra boca.
- El jugador automático (`-autoplay`) solo se orienta en la planta baja: si el fusible cae arriba, no completa la misión.
- Sin espectadores: quien cae espera a que lo levanten.
- La reconexión de 60 s (T-21) sigue sin implementarse.

## 9. Pendiente de decisión
1. **Derribo sin límite de tiempo ni de veces.** ¿Debe haber muerte definitiva? D-08 solo fija que el derribo va antes.
2. **T-19 / ADR-0008:** aprobar o no la Red de Escalada con los datos de la prueba.
3. **El Huésped:** ¿se queda como aparición inofensiva o será una criatura que caza (entonces entra en D-06)?
