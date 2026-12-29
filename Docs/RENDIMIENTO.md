# Rendimiento en equipos modestos

Encargo del usuario (2026-12-27): que el juego corra lo mejor posible **sin tarjeta gráfica dedicada**. Referencia: su portátil con i3 y gráfica integrada, que en «Bajo» daba unos 30 FPS y en el bosque menos.

**Estado:** implementado en local y medido en el PC de desarrollo. **Falta medirlo en el i3**, que es lo que decide.

## 1. Resultado medido

RTX 3060 + i5-10400F, nivel «Bajo», editor. «Antes» y «ahora» en la misma tanda y con la misma vista (`PerfVariants*`, variante 17). La gráfica se mide dibujando a 7680×4320 para que esté ocupada de verdad: con el tamaño normal espera al procesador y el dato engaña.

| Punto | Gráfica | Procesador | Triángulos por fotograma |
|---|---|---|---|
| Bosque, carretera | 20,1 → 9,3 ms | 10,1 → 6,9 ms | 7,0 → 1,9 M |
| Bosque, antena | 25,9 → 8,6 ms | 8,2 → 6,1 ms | 5,6 → 1,4 M |
| Laboratorio | 12,9 → 7,5 ms | 7,0 → 5,7 ms | 2,3 → 1,2 M |
| Planta alta, Dirección | 13,2 → 8,3 ms | 6,7 → 5,8 ms | 3,6 → 1,6 M |

«Muy bajo» quita entre un 8 y un 28 % más de trabajo a la gráfica que «Bajo». En «Alto», en el editor, el bosque da entre 74 y 101 FPS.

Además, fuera de esa comparación: la interfaz pasa de 2,4 a 1,2 ms por fotograma. Son tiempos para comparar, no los FPS del juego compilado.

## 2. Qué se cambió

| Cambio | Afecta a | Dónde |
|---|---|---|
| **GPU Resident Drawer apagado.** No aplica la oclusión calculada: dibujaba lo tapado por paredes y costaba más procesador. | Todos | `PC_RPAsset` |
| **Mallas de sombra:** el decorado fijo proyecta su sombra con copias unidas por celdas de 6 m, no con las mallas de hasta 180.000 triángulos y 39 materiales. Las piezas pequeñas y los muros no se reducen. | Todos | `ShadowMeshes`, `ShadowMeshBuilder` |
| **Lo que tapa la niebla no se dibuja** en el bosque, y las sombras de la luna llegan solo hasta donde se ven. | Todos | `ForestSight` |
| **Contorno de los objetos** solo a menos de 5 m; ya se desvanecía a 4 m, pero se dibujaba siempre. Los objetos muy pequeños se dejan de dibujar de lejos, nunca a menos de 16 m. | Todos | `ItemOutline` |
| **Mesh LOD** en criaturas y en el mono de juguete (de 73.700 a 6.800 triángulos de lejos). | Todos | `MeshLodBuilder` |
| **Interfaz:** esferas, reglas y latido en texturas ya hechas; textos y medidas guardados. | Todos | `HudGauge`, `HudSkin` |
| **Preparación durante la carga:** sonidos en un hilo aparte y, tras la pantalla de carga, mallas y sombreadores de criaturas y objetos. | Todos | `World/Warmup` |
| Escalado lineal en vez de FSR, una sola cascada de sombra, sin filtro anisótropo, niebla de una octava, menos detalle de lejos. | «Bajo» y «Muy bajo» | `GraphicsPreferences`, `FogBank.shader` |
| **Nivel «Muy bajo»**: escena a la mitad de resolución y texturas bajas. | Nuevo | `GraphicsPreferences` |

**Segunda tanda (2026-12-28).** En el i3, el usuario midió 50-60 FPS en el laboratorio, 30-40 en el bosque y 10-20 en las cinemáticas.

| Cambio | Afecta a | Dónde |
|---|---|---|
| **Cinemáticas:** la cámara del jugador seguía dibujando el mapa entero debajo de la de cine. Ahora se apaga mientras dura la película. | Todos | `FilmScreen` |
| En las cinemáticas la niebla se abre y se dibujaba hasta 165 m; se corta donde queda menos de un 5 % de contraste. | «Bajo» y «Muy bajo» | `ForestSight` |
| Bosque: las plantas menudas no dan sombra, los objetos pequeños dejan de darla a más de 8 m y lo casi tapado por la niebla se oculta un poco antes. | «Bajo» y «Muy bajo» | `ForestSight` |

**«Muy bajo» no gasta más procesador que «Bajo»:** es el mismo trabajo a menor resolución. Su porcentaje de uso puede subir porque hace más fotogramas por segundo. Se probó a acortar las sombras de la luna a 14 m (y a 25 m en las cinemáticas) y se descartó: aclaraba el fondo del bosque.

**Errores corregidos**
- El primer arranque elegía la calidad por la memoria de vídeo declarada. Las integradas declaran varios GB compartidos y podían acabar en «Medio» o «Alto». Ahora se reconocen por el nombre y empiezan en «Bajo».
- «Restablecer» ponía todo en «Alto». Ahora pone el nivel recomendado para ese equipo.
- Con sincronización vertical, un equipo que no llega a los Hz del monitor puede quedarse clavado en la mitad (30 de 60). Ahora la sincronía se suelta sola y vuelve cuando el equipo llega.

- Si quedaba otro gestor de red parado de una partida anterior, el nuevo arrancaba pero el juego seguía mirando al viejo y las criaturas no aparecían. `SessionService` se asegura de que mande el que arranca.
- A Dogdi no le contaban, para el brillo de los dientes, las lámparas que estaban apagadas por no verse cuando apareció.

**Probado y descartado**, para no repetirlo:
- **Apagar las luces sin sombra que quedan tras paredes** (unas 100 en el laboratorio). La gráfica ahorra un 6-12 %, pero decidir cuáles con rayos cuesta de 0,3 a 0,8 ms de procesador. Con `CullingGroup` es barato, pero solo apaga 26-50 y no se nota.
- **Pase de profundidad previo.** Un 22 % menos de gráfica por píxel en el bosque, a cambio de un 20-45 % más de triángulos: en una integrada puede salir a perder.
- **Bajar el tiempo máximo por fotograma** (`TimeManager`, de 0,33 a 0,1 s) para que la física no repita tantos pasos tras un parón. Cada paso cuesta 0,05 ms: no ahorra nada, y altera los tiempos (el pelo de Vanesa no volvía a su sitio en la prueba).
- **Mesh LOD en generadores y camionetas.** Obligaría a subir de nuevo `Forest.asset` (167 MB) para ahorrar poco: ya los oculta la niebla.

## 3. Al cambiar el mapa

Las mallas de sombra salen de la geometría de la escena. Los generadores del laboratorio y del bosque ya las rehacen. Si se cambia el decorado a mano: **«SOMETHING WAITS → Rendimiento → Generar mallas de sombra»** (unos 2 minutos).

Si no coinciden, el juego avisa en la consola y vuelve a las sombras originales, más lentas pero correctas. `ShadowMeshTests` lo detecta.

Un sonido grabado nuevo se añade a `WarmupSounds`; si falta, se carga al pedirlo, como antes.

## 4. Cómo medir

Con ventana, nunca en `-batchmode`, y sin tocarla mientras dura:

| Prueba | Qué da |
|---|---|
| `LowEndLabTests`, `LowEndForestTests` | Tiempos por punto, coste por script, memoria y geometría a la vista |
| `PerfVariantsLab`, `PerfVariantsForest` | Lo mismo quitando una pieza cada vez, y «como estaba antes» |

Variables: `SW_PERF_TAG` (nombre), `SW_PERF_LEVEL=high`, `SW_PERF_SPOTS=carretera,torre`, `SW_PERF_VARIANTS=0,16,17`. Salida en `BuildLogs/gama_baja/`.

En el juego: Opciones → Gráficos → **«Mostrar fotogramas»** enseña FPS y milisegundos de CPU y GPU. El mayor de los dos es el que frena.

## 5. Siguiente paso posible

**IL2CPP** en vez de Mono suele acelerar los scripts. Requiere instalar «Windows Build Support (IL2CPP)» desde Unity Hub. Sin hacer: solo merece la pena si en el i3 frena la CPU.
