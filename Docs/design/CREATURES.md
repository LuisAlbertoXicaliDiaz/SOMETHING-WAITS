# Criaturas — SOMETHING WAITS

> Estado: diseño de v1.0. Las decisiones oficiales están en [`../DECISIONS.md`](../DECISIONS.md).
> Lo que aquí figura como "propuesta" no es definitivo hasta validarse en pruebas de juego.

## 1. Reglas comunes (aprobadas)
- Solo aprenden de lo percibido; sin omnisciencia; memoria limitada con deterioro y confianza.
- **Sin memoria entre partidas** en v1.0.
- **Identidad desconocida** al inicio; el Investigador la identifica con **dos evidencias independientes** (D-17). Las evidencias concretas de cada criatura están pendientes.
- **Derriban antes que matar.**
- **No imitan voces humanas** ni se hacen pasar por jugadores. Producen solo sonidos propios (pasos, respiraciones, gruñidos, golpes, sonidos ambientales).
- No perciben pings de interfaz ni **el chat de voz por proximidad** (C-06). Sí perciben sonidos físicos de los jugadores dentro del alcance de sus sensores.
- La memoria nunca recibe información de espectadores (D-16) ni del chat de voz (C-06). Si las frases rápidas son perceptibles está pendiente (C-07).

### 1b. Lo que aprenden y cómo se nota (2026-12-28, valores propuestos por Claude, sin confirmar)
Regla del GDD: una adaptación que el jugador no nota no existe. Todo se olvida al acabar la partida.

| Aprende | Con qué | Qué hace | Cómo se nota | Quién |
|---|---|---|---|---|
| **Escondites** (ya existía) | Dos veces descubierta a alguien dentro, o perderlo junto a él | Se acerca rondando y lo **araña** una vez, sin abrirlo ni mirar dentro. Después, dar con alguien ahí sube 15 puntos más (`CreatureBrain.MarkedBonus`) | Tres arañazos que se oyen y la marca en el mueble toda la partida, para todos | Rastreador, Huésped, Cabrío, Carnicero |
| **Rutas** (ya existía) | Por dónde pasan y por dónde huyen | Se adelanta o espera callada donde más pasan | **Huellas húmedas** en los últimos 10 m hasta donde espera; se secan en 100 s. Sin aparato | Las mismas |
| **Linterna** (nuevo) | Tres destellos separados en unos minutos; se olvida si dejan de hacerlo | El **Observador** se planta a unos 10 m, fuera de su alcance, hasta 14 s: si la apagan, viene; si no, da la vuelta. El **Rastreador** se sale del haz una vez cada 14 s en vez de chillar; de cerca, alumbrarlo lo sigue delatando | Se ve: uno espera al borde de la luz y el otro se aparta | Observador, Rastreador |
| **Esquivas** (ya existía) | Hacia qué lado se apartan | Corrige el salto hacia ese lado | Sin señal propia | Rastreador, Cabrío |

El Trepador y el Residente aprenden rutas, pero no arañan ni dejan huellas: van por el techo y por la pared. Dogdi no aprende. Código: `PreyPatterns`, `CreatureBrain.Mark`, `CreatureMarks`, `AmbushPrints`. En el host, F3 enseña lo que ha aprendido cada una.

## 2. Composición (aprobada)
- Máximo **2 simultáneas**; **1** en solitario y dificultades bajas.
- **Residente + Trepador: prohibidas juntas** en v1.0 (reconsiderable tras balance).

Matriz de compatibilidad:

| | Rastreador | Observador | Residente | Trepador |
|---|---|---|---|---|
| **Rastreador** | — | ✅ Permitida | ✅ Permitida | ✅ Permitida (sin persecución y emboscada sobre la misma zona) |
| **Observador** | | — | ✅ Permitida | ⚠️ Desaconsejada (peso bajo) — *propuesta* |
| **Residente** | | | — | ❌ **Prohibida** (D-14) |
| **Trepador** | | | | — |

## 3. Creature Kit (núcleo compartido) — propuesta técnica
- **Perception:** sensores Vista · Oído · Rastro · Vibración (orientados según la cabeza, válidos desde el techo).
- **EventLog → Memory → Analyzer:** eventos percibidos, memoria por zonas con olvido y confianza, detectores de tendencias (rutas, permanencia, detención, reparación, agrupación, ruido).
- **Brain:** utilidad + máquina de estados jerárquica + enfriamientos + error + tokens del director + tope de estrategias activas.
- **Movement:** `GroundLayer` (NavMesh) y `ClimbLayer` (Red de Escalada) — ADR-0008.
- **Abilities / Stimuli / NetPresenter.** `LightService` compartido en `SW.World` — ADR-0009.
- El núcleo nunca referencia a una criatura concreta.

### CreatureDefinition (ScriptableObject)
Identidad y firma sonora · stats por capa · perfiles de sensores · perfil de memoria · pesos del analizador · estrategias, estados y habilidades · `MovementCapabilities` · `LightResponse` · debilidades y contrajuego · coste de amenaza · etiquetas · incompatibilidades · requisitos de mapa · uso de tokens.

## 4. Las cuatro criaturas (propuestas de diseño)

| | **Rastreador** | **Observador** | **Residente** | **Trepador** |
|---|---|---|---|---|
| Fantasía | Depredador que no suelta el rastro | Algo te mira desde la oscuridad | Esta zona es suya | "Estaba encima de ti todo el tiempo" |
| Distancia | Media → corta | Larga | Variable | Muy corta |
| Sentido clave | Rastro | Vista | Vibración en su territorio | Vibración + vista hacia abajo |
| Mecánica | Rastros que se desvanecen | Exposición acumulada | Territorio, puertas, energía, nidos | Paredes, techos, conductos; emboscada en caída |
| Aprende | Rutas repetidas | Zonas de permanencia | Zonas de reparación | Zonas de detención |
| Debilidad | Agua/químicos borran rastros; puertas lo frenan | Luz intensa, bengalas, romper línea de visión | Débil fuera de su territorio; restaurar energía | Luz directa; zonas iluminadas; sensores; vulnerable en el suelo |
| Contrajuego | Separarse, variar rutas | Cobertura, vigilar en parejas | Recuperar zonas | Mirar arriba, iluminar, sellar rejillas |
| Etiquetas | `pursuit, tracking, ground` | `stalker, long-range, light-weak` | `territorial, environment, power-control` | `ambush, vertical, close-range, light-averse` |

> **Residente:** la columna de arriba describe la versión 1. Se rediseña para vivir dentro de la pared (D-22): [`RESIDENTE_V2.md`](RESIDENTE_V2.md).

### Trepador — reglas específicas
- **Aprobado:** sin "arrastre" en v1.0 (D-12). Limitado a **interiores** en la Estación forestal (D-13), sobre estructuras diseñadas para su navegación vertical.
- Propuesta: emboscada en caída que **derriba**, con aviso previo (polvo, goteo, chasquidos, sombra en la linterna) de duración superior a la latencia de red; no embosca dos veces seguidas al mismo jugador; el director concede cada emboscada; repliegue obligatorio tras atacar.
- Requisito de arte: techos con detalle y siluetas legibles.

### El Carnicero (solo en el bosque) — pedido por el usuario, comportamiento sin confirmar

Criatura pedida el 2026-12-24. En el menú, «The Butcher». Lo que sigue lo propuso Claude y **está sin confirmar**.

- Cuerpo enorme y cosido, mandil de cuero, cara de cerdo como una careta con las cuencas vacías y pelo negro largo.
- **A cuatro patas** ronda y hoza, con el hocico en el suelo y arrastrando una cadena. Es lento (1,3 m/s).
- **No distingue lo que está quieto y a oscuras.** Si le llega un olor se acerca, olfatea unos 4,5 s y se va. Moverse, hacer ruido o encender la linterna delante de él lo despierta.
- **Se pone de pie** chillando durante 1,9 s y persigue a 4,1 m/s: más que andando (3,2) y menos que corriendo (5,2).
- Levanta la pezuña 0,75 s antes de golpear. Después se marcha y deja margen para levantar al caído.
- Escondites: como el Cabrío. Seguro solo si ve entrar a alguien o ve luz dentro.
- Con un dardo se le doblan las patas y cae sobre la tripa; si estaba de pie, primero se viene abajo a cuatro patas.
- Código en `Creatures/Swine/`; cuerpo en `ArtSource/Creatures/Rediseno/cerdo.py` y `cerdo_juego.py`.

### The Hound, «Dogdi» (solo en el Bioterio del laboratorio) — diseño aprobado por el usuario

Octava criatura (2026-12-26). Reglas completas en [`DOGDI.md`](DOGDI.md). **Construida en local; falta que la pruebe el usuario.**

- Está en todas las partidas del laboratorio, no pasa por el sorteo ni cuenta para el máximo de dos. No sale del Bioterio.
- **Acecha a oscuras:** solo se ven dos ojos rojos, brillantes también de lejos (pedido por el usuario). Ni se le oye ni lo delata el latido. Tras 1,5 s con los ojos a la vista puede ladrar y saltar.
- Persigue de 4 a 7 s según la dificultad y vuelve a otro rincón. Alumbrado de cerca ataca igual; ya lanzado, solo lo echa la linterna mantenida en la cara de 1 a 2,5 s (2026-12-27).
- Guarda la celda de su cuidador: la primera vez avisa con un gruñido, y dentro no muerde nunca.
- Aúlla a lo lejos si no hay nadie a menos de 24 m (**elegido por Claude, sin confirmar**): se sabe que está suelto, no dónde.
- Código en `Creatures/Hound/`; cuerpo y movimientos en `ArtSource/Creatures/Hound/`.

## 5. Afinidad por mapa (propuesta, a validar)

| | Hospital | Laboratorio | Estación forestal |
|---|---|---|---|
| Rastreador | Alta | Alta | Muy alta |
| Observador | Media | Baja | Muy alta |
| Residente | Muy alta | Alta | Media |
| Trepador | Alta | Muy alta | Baja (solo interiores) |

## 6. Orden de implementación (propuesta)
Rastreador (prototipo) → Observador (prueba de reutilización) → Trepador → Residente. Prueba técnica aislada de la Red de Escalada en la Fase 2.

## 7. Eliminado
**Imitador**, sensor electrónico, detector de uso de radio y cualquier engaño basado en voz.
