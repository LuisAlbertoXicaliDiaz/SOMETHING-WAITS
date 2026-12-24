# Más objetos, tarjetas de colores y contenedores (D-20)

Pedido del usuario (2026-12-17):
- Que la partida no sea tan fácil, con más objetos.
- Puertas cerradas para entrar a las zonas nuevas.
- Puertas de otros colores.
- Que algunas tarjetas abran taquillas o lugares que ya existen, para explorar abriendo cosas y no solo encontrar objetos tirados.
- Una cinemática inicial y una final del escape en el ascensor.

**Estado:** aprobado por el usuario el 2026-12-17 e implementado ese mismo día, sin commit. Falta que el usuario lo pruebe en partida. Lo que quedó distinto o concretado está en §7.
Las cinco piezas de §3 las aprobó una por una («estos… anótalos para implementarlos»). Las tarjetas de colores y los contenedores nacen de sus peticiones de puertas de otro color y de tarjetas que abran taquillas.

Reglas que se mantienen:
- Todo el mapa se puede completar con un solo jugador (D-19).
- Cada llave aparece siempre antes de la puerta o el contenedor que abre. Lo comprueban `MissionLayoutPlan` y sus pruebas.
- El host decide qué hay dentro de cada contenedor. Ningún cliente lo sabe hasta abrirlo.
- La criatura solo oye el ruido de abrir si está dentro de su alcance (C-05). Nada de voces (C-03, C-06).
- Los datos de equilibrio van en ScriptableObjects: ruido, tiempos y cuántos objetos pide cada dificultad.

## 1. Tarjetas de colores

Cada puerta y cada contenedor con cerradura llevan un lector, una franja y una luz de su color. El plano de evacuación los marca igual.

| Tarjeta | Qué abre | Dónde suele estar |
|---|---|---|
| Roja *(existe)* | Lo de ahora, más Muestras desde el ala técnica (junto al nido). | Igual que ahora. |
| **Azul** | Muestras por el rellano, Observación, el archivador cerrado del Archivo y los armarios de reactivos. | Contenedores libres de la planta baja: archivo, dormitorios, vestuarios. |
| **Verde** | Oficina del Muelle, caseta de la entreplanta, un nicho del Depósito, la nevera de Muestras y la taquilla del encargado. | Contenedores que abre la azul. |
| **Amarilla** | Sala del generador, subestación y cuadros eléctricos (fusibles). | Muelle o entreplanta, en contenedores que abre la verde. |
| Negra *(existe)* | Dirección (zona final). | Igual que ahora. |

## 2. Contenedores que se abren

| Lugar (ya existe) | Contenedor | Se abre con |
|---|---|---|
| Vestuarios | Taquillas de pared que no son escondite | Libres. Una tiene candado y se abre con el destornillador. |
| Despacho, Dirección, oficina del Muelle | Cajones de escritorio | Libres. |
| Archivo | Archivadores metálicos | Libres. Uno se abre con la tarjeta azul. |
| Depósito | Nichos | Libres, pero hacen mucho ruido. Uno se abre con la tarjeta verde. |
| Laboratorio y Muestras | Armarios de reactivos con puerta de cristal | Tarjeta azul. |
| Muestras | Nevera de muestras (aquí está el vial) | Tarjeta verde. |
| Bombas y Generador | Cuadros eléctricos (fusibles) | Tarjeta amarilla o destornillador. |
| Quirófano | Carro de instrumental | Libre. |
| Muelle | Jaula de material | Cizalla. |
| Muelle | Contenedor de carga | Palanca (es lo que más ruido hace). |
| Oficina del Muelle | Caja fuerte | Código de la nota. |
| Caseta de la entreplanta | Taquilla del encargado | Tarjeta verde. |

- Hay más contenedores que objetos: algunos están vacíos o tienen un señuelo.
- Abrir tiene animación corta y ruido según el tipo: un cajón suena poco, una taquilla algo más y forzar con la palanca mucho.

## 3. Objetos nuevos (aprobados uno por uno)

| Objeto | Para qué sirve |
|---|---|
| **Cizalla** | Corta la cadena de la puerta bombas → Muelle y la de una jaula de material dentro del Muelle, que tiene un objeto dentro. |
| **Manivela** | Sube la persiana metálica de un andén del Muelle y abre un atajo nuevo. Mientras se gira hace ruido y la criatura lo oye. |
| **Segundo fusible** | El generador pide 2 fusibles. |
| **Vial de muestra** | Sale de un tanque de Muestras y se mete en el escáner de Dirección. Sin él, el ascensor no arranca. Es el nuevo objetivo final, junto con la tarjeta negra y la credencial. |
| **Nota con código** | Un papel con un número de 4 cifras, distinto en cada partida, para el teclado de la caja fuerte de la oficina del Muelle. Dentro hay un objeto: una tarjeta, un fusible o baterías. |

El código lo genera el host con la semilla de la partida y solo se ve al leer la nota.

## 4. Cuántos objetos hacen falta

- **Ahora:** 6 obligatorios.
- **Con esto:** unos 12 obligatorios:
  - tarjetas roja, azul, verde, amarilla y negra;
  - credencial;
  - destornillador y palanca;
  - cizalla;
  - 2 fusibles;
  - vial.
- La manivela y el código son atajos y premios opcionales.

**Propuesta por dificultad** (pendiente de confirmar):
- **Fácil:** sin tarjeta amarilla y con 1 fusible.
- **Normal:** todo lo de arriba.
- **Difícil:** además, la caja fuerte guarda la tarjeta negra.

## 5. Cinemáticas

- **Inicial (unos 25 s):**
  - texto de radio en subtítulos;
  - plano del grupo ante la esclusa, con los personajes reales;
  - la cámara avanza por el pasillo y se ve un instante la silueta de la criatura;
  - corte a primera persona.
  - Se puede saltar si votan todos (la votación ya existe). El host la inicia y todos la ven a la vez. Mientras dura, nadie se mueve y la criatura no actúa.
- **Final (unos 30 s):**
  - el vial encaja en el escáner y el ascensor se enciende;
  - las puertas se cierran y la criatura las golpea;
  - el ascensor sube por el hueco;
  - las puertas se abren en un muelle exterior de noche, con lluvia;
  - se funde a negro y aparece la pantalla de resultados.
  - Se ve el hueco de los caídos y la escena se adapta si escapa uno solo.

## 6. Orden de trabajo

1. Sistema de contenedores: abrir, cerrar, cerradura, ruido y reparto dentro.
2. Tarjetas azul, verde y amarilla, con sus puertas y contenedores de color.
3. Cizalla, manivela con persiana, segundo fusible, vial con escáner y nota con caja fuerte.
4. Cinemática final del ascensor.
5. Cinemática inicial.

Entre bloques: pruebas EditMode y PlayMode de lo afectado, y prueba del usuario en su .exe.

## 7. Cómo quedó (2026-12-17)

- **31 muebles que se abren**, colocados solos contra paredes libres: 7 taquillas, 7 armarios bajos, 4 vitrinas de reactivos, 2 neveras, 4 cuadros eléctricos, 4 cajas de carga, 1 jaula y 2 cajas fuertes.
  - 20 se abren libres.
  - 1 pide la tarjeta azul, 1 la verde y 4 la amarilla: son los cuadros eléctricos.
  - 2 piden la palanca, 1 la cizalla y 2 el código.
  - Abrir hace ruido y la criatura lo oye si está cerca. Lo que hay dentro no se apunta ni se coge hasta abrir.
- **Puertas nuevas:**
  - azules en Muestras (rellano y nido);
  - verdes en la oficina del Muelle y en la caseta de la entreplanta;
  - la cadena de la puerta Muelle–Bombas se corta con la cizalla;
  - la persiana entre la escalera este y el Muelle se abre con la manivela.
  - Cerradas, cortan el paso a la criatura, igual que las de la tarjeta roja.
- **Segundo fusible:** el panel central muestra cuántos van, por ejemplo «(1/2)».
- **Vial:** se analiza en el escáner de Dirección. Sin él, con la luz ya de vuelta, el ascensor no responde.
- **Nota con el código:** 4 cifras que cambian en cada partida. Desde el 2026-12-23 se marca a mano en el teclado: basta con saber el número, sin llevar la nota.
- **Reparto:** cada objeto entra solo en el mueble que le corresponde. Las tarjetas de color van en muebles; el vial, en una nevera; el segundo fusible, en un cuadro. Se comprueba con 120 semillas por dificultad, sin partidas imposibles.
- **Cinemática inicial:**
  - primero, cámaras de vigilancia con la radio de Central en subtítulos;
  - después, el grupo ante la compuerta visto desde el fondo de la esclusa, con su personaje real;
  - la cámara avanza por el pasillo central y la criatura cruza un instante;
  - corte a primera persona.
- **Cinemática final:**
  - el escáner en verde con el vial;
  - desde el rellano, la cabina se cierra con el grupo dentro y la criatura se lanza contra las puertas;
  - desde dentro, los golpes abollan las puertas y la luz parpadea;
  - el hueco, visto desde arriba y desde el fondo, donde la criatura se queda mirando;
  - la llegada a un muelle exterior de noche, con lluvia y farolas;
  - fundido y resultados.
  - En la cabina van copias quietas de los personajes de quienes escaparon. El hueco de los caídos queda vacío, y si escapa uno solo va en el centro.
- **Cómo funcionan las dos:** las lanza el host, todos las ven a la vez y se omiten si votan todos.

