# SOMETHING WAITS / ALGO TE ESPERA

*"You taught it how to find you."*

Juego de terror cooperativo en primera persona (1–6 jugadores) para PC, desarrollado en Unity 6000.6.2f1 (URP) con Netcode for GameObjects.

![Pantalla de inicio: el mono de cuerda bajo un farol, en el bosque](Docs/images/menu.jpg)

[Lo nuevo](#lo-nuevo) · [Mapas](#mapas) · [Criaturas](#criaturas) · [Personajes](#personajes) · [Capturas](#capturas) · [Cómo jugar](#cómo-jugar) · [Documentación](#documentación)

## Estado
**Prototipo jugable, en pruebas.** Dos mapas completos, de 1 a 6 jugadores: entrar, cumplir la misión y salir vivos mientras algo os busca por el ruido, el olor y la luz.

- **Dos mapas:** el laboratorio y el bosque.
- **Siete criaturas**, cada una con su forma de cazar, su susto y sus animaciones. Una de ellas solo sale en el bosque.
- **Ocho personajes** con habilidad, ventaja, límite e historia propios. No se repiten dentro del equipo.
- **Cuatro dificultades:** Fácil, Normal, Difícil y Pesadilla, con todas las criaturas del mapa a la vez.
- **Partidas distintas:** cambian los objetos, las puertas cerradas, las salas sin luz y parte de los objetivos.
- **Más de 70 notas** que cuentan qué pasó en cada sitio.
- **Mando** compatible en partida y en los menús, y teclas configurables.

**Pendiente:** probar en partida lo último (la torre, Vanesa, la lluvia y las pantallas de carga), jugar con varias personas en equipos distintos, medir el rendimiento con seis jugadores (objetivo: 60 FPS a 1080p), chat de voz y Steam. La trama de las notas es provisional. El estado de cada decisión está en el [registro](Docs/DECISIONS.md).

## Lo nuevo

**Mapas**
- **El bosque**, un segundo mapa entero, con misión, encargos, notas, cinemáticas y criatura propios.
- **Torre de vigilancia** en el bosque: se sube por fuera, tiene escondites y desde arriba la niebla queda debajo como un mar.
- **Ala oeste** en la planta alta del laboratorio.
- **Compuerta del sótano:** se suelta al vaciar el agua y guarda equipo.
- **Sirena de comida** en el Bioterio: atrae a las criaturas y las entretiene un rato.

**Criaturas**
- **El Carnicero**, la séptima, solo en el bosque. Su voz sale de grabaciones de cerdos reales.
- Las que acechan también atacan **a oscuras**: quedarse sin linterna ya no es estar a salvo.
- Los cuerpos de los tubos de Criogenia están rehechos. Conviene no acercarse mucho.

**Personajes**
- **Roles con habilidad** para todos, y dos personajes nuevos: Andrés, el guardabosques, y Vanesa, la vigía forestal.
- Nombre propio encima del personaje, historia de cada uno y animaciones nuevas al andar, apuntar y esconderse.
- Los compañeros ven dónde te escondes y hacia dónde apuntas.

**Pantallas**
- **Inicio** con una escena en vivo, **sala previa** para elegir nombre y personaje, y **expediente** de criaturas que solo enseña un trozo de cada una.
- Mapa y dificultad se eligen con fotos y arañazos, y hay **pantallas de carga** con la foto del mapa.
- **HUD nuevo** para la vida, la linterna, los objetos, los objetivos y la habilidad.
- **Caja fuerte** con teclado para marcar el código a mano.
- **Opciones** ampliadas de gráficos, sonido y controles, con una ficha de cada ajuste, y créditos.
- Pantalla de **derrota** con el parte del incidente.

## Mapas

### El laboratorio (Instalación 04)
Planta baja, planta alta con ala oeste, Muelle de carga, Bioterio y Sótano inundado.

**Misión:** autorizar la entrada, arrancar el generador, poner en marcha los sistemas del nivel, cruzar contención, llamar al ascensor y escapar.

### El bosque (Estación Forestal 02)
Un recinto vallado de unos 89 × 75 m, con trece edificios pequeños unidos por senderos, un lago, una antena y una torre. Hay niebla densa, chaparrones e interiores a oscuras.

**Misión:** abrir la verja, reunir **seis muestras del 07**, una por zona y en un sitio distinto cada vez, llamar al teleférico y aguantar hasta que llegue.

**Encargos opcionales**, con premio:

| Encargo | Qué hay que hacer |
|---|---|
| **La ronda del guarda** | Firmar los cinco relojes de ronda |
| **La línea de la antena** | Conectar tres cajas en su orden |
| **Los faroles del lago** | Encender los tres faroles |
| **Las tres columnas** | Encender tres señales de humo y marcarlas desde lo alto de la torre |

| ![Verja de la estación](Docs/images/bosque_verja.jpg) | ![Reunir las muestras del 07](Docs/images/bosque_objetivo.jpg) |
| --- | --- |
| La verja de la estación | La misión y los encargos en pantalla |
| ![Acampada](Docs/images/bosque_acampada.jpg) | ![Muelle del lago](Docs/images/bosque_muelle.jpg) |
| La acampada | El muelle del lago |
| ![Torre de vigilancia](Docs/images/torre.jpg) | ![Caseta de la torre](Docs/images/torre_caseta.jpg) |
| La torre de vigilancia | La caseta, con la mesa del buscador de incendios |
| ![Una muestra del 07](Docs/images/bosque_muestra.jpg) | ![Teleférico](Docs/images/bosque_teleferico.jpg) |
| Una muestra del 07 | El teleférico, la única salida |
| ![Matadero abandonado](Docs/images/bosque_matadero.jpg) | ![Calavera en una estaca](Docs/images/bosque_calavera.jpg) |
| El matadero abandonado | Alguien ha dejado avisos |

Las dos imágenes de la torre son vistas del editor: en partida está más oscuro.

## Criaturas

> Esta sección muestra a las criaturas enteras y cuenta cómo cazan. En el juego solo se ve un trozo de cada una; sáltatela si quieres descubrirlas jugando.

<details>
<summary><b>Ver las siete criaturas</b></summary>

![Las siete criaturas en el juego](Docs/images/criaturas_siete.jpg)

| Criatura | En el menú | Cómo caza |
|---|---|---|
| **Rastreador** | The Stalker | A cuatro patas y también por los conductos. Te encuentra por el oído, el olfato y el rastro. |
| **El Huésped** | The Guest | Anda tarareando y acelera cuanto más te ve. Si te pierde, corta el paso y registra. |
| **Observador** | The Watcher | Solo se mueve cuando nadie lo mira. La luz de cerca lo ahuyenta. |
| **Trepador** | The Crawler | Acecha desde el techo y se deja caer encima. |
| **Residente** | The Dweller | Vive dentro de las paredes. El ruido lo atrae: primero es un bulto y después sale. |
| **Cabrío** | The Ram | Se para a comer, acude a la sangre y embiste. |
| **El Carnicero** *(solo bosque)* | The Butcher | Ronda despacio, hozando y arrastrando una cadena. No distingue lo que está quieto y a oscuras; si te descubre, se pone de pie. |

</details>

## Personajes

![Los ocho personajes](Docs/images/personajes_ocho.jpg)

La habilidad se usa con **Q**. Ninguna es obligatoria para acabar la misión.

| Personaje | Habilidad | Ventaja | Límite |
|---|---|---|---|
| **Tomás**, técnico | Recarga las linternas cercanas | Arranca los generadores antes y con menos ruido | Sus pasos suenan más |
| **Elena**, médica | Cura una herida o evita que un caído se desangre | Reanima más rápido y ve quién está herido | Correr la cansa antes |
| **Héctor**, investigador | Ilumina las huellas; con dos pruebas dice qué criatura es | Nota si algo acaba de pasar por ahí | El aparato hace ruido |
| **Damián**, explorador | Pasos casi mudos durante unos segundos | Recupera antes el aliento | Baja sin batería de repuesto |
| **Valeria**, comunicadora | El equipo ve la silueta de cada uno a través de las paredes | Siempre ve a los compañeros cercanos | Gasta su linterna |
| **Mateo**, logística | Deja una batería en el suelo | Baja con una batería de más | Con los huecos llenos va más despacio |
| **Andrés**, guardabosques | Deja un farol encendido que no se apaga | Sus pasos hacen menos ruido | Se cansa antes |
| **Vanesa**, vigía forestal | *Ojo de venado*: el equipo ve una columna de luz donde se mueve cada cosa | Correr la cansa menos | Tarda más con los generadores |

Las cifras exactas están en [Roles](Docs/design/ROLES.md).

## Capturas

### Menús y partida
| ![Crear partida](Docs/images/crear_partida.jpg) | ![Pantalla de carga del bosque](Docs/images/carga_bosque.jpg) |
| --- | --- |
| Crear partida: mapa, dificultad y criaturas | Pantalla de carga |
| ![Siluetas de los compañeros](Docs/images/siluetas.jpg) | ![Teclado de la caja fuerte](Docs/images/caja_fuerte.jpg) |
| La habilidad de Valeria y el HUD | La caja fuerte |
| ![Dentro de una taquilla](Docs/images/escondido.jpg) | ![Compuerta del sótano](Docs/images/compuerta.jpg) |
| Escondido en una taquilla | La compuerta del sótano, ya sin agua |
| ![Opciones](Docs/images/opciones.jpg) | ![Derrota](Docs/images/derrota.jpg) |
| Opciones | Si caéis todos |

### El laboratorio
| ![Pasillo sin energía, a la luz de la linterna](Docs/images/portada_pasillo.jpg) | ![Entrada](Docs/images/entrada.jpg) |
| --- | --- |
| Pasillo sin energía | Entrada y control de acceso |
| ![Tanques del laboratorio](Docs/images/laboratorio_tanques.jpg) | ![Almacén](Docs/images/almacen.jpg) |
| Laboratorio principal | Almacén |
| ![Generador](Docs/images/generador.jpg) | ![Contención](Docs/images/contencion.jpg) |
| Generador con el fusible colocado | Contención |
| ![Invernadero](Docs/images/invernadero.jpg) | ![Criogenia](Docs/images/criogenia.jpg) |
| Invernadero | Criogenia |
| ![Quirófano](Docs/images/quirofano.jpg) | ![El nido](Docs/images/nido.jpg) |
| Planta alta: quirófano | Planta alta: el nido |
| ![Muelle de carga](Docs/images/muelle.jpg) | ![Sótano](Docs/images/sotano.jpg) |
| Muelle de carga | Bajada al Sótano |
| ![Dormitorios](Docs/images/dormitorios.jpg) | ![Extracción](Docs/images/extraccion.jpg) |
| Dormitorios | Ascensor de extracción |

### En equipo
| ![Derribado](Docs/images/derribado.jpg) | ![Reunidos en el ascensor](Docs/images/partida_ascensor.jpg) |
| --- | --- |
| Un compañero te está reanimando | Reunidos en el ascensor (prueba automática con seis jugadores) |

Las del laboratorio y las de equipo son de versiones anteriores del prototipo.

## Cómo jugar

### Con el ejecutable (Windows)
1. Descarga el `.rar` de la versión más reciente en [Releases](https://github.com/LuisAlbertoXicaliDiaz/SOMETHING-WAITS/releases) y descomprímelo entero.
2. Abre el juego. Uno elige **Crear partida → Crear sala** y dice en voz alta o copia el **código de seis letras y números** de su cinta; los demás lo escriben o lo pegan en **Unirse a una partida**.

Las salas con código están desde la **v0.4.0**. En las anteriores se entra con la IP de quien crea la partida y el puerto 7777.

Todos necesitan **la misma versión** e internet. Funciona entre casas distintas sin tocar el router ni tener cuenta de Epic. Sin internet se puede jugar solo. Si las salas no arrancan, instala **Instalar si fallan las salas - Visual C++.exe**, que viene en la misma carpeta.

### Desde Unity
1. Abre el proyecto y elige **SOMETHING WAITS → Abrir laboratorio (Lab_01)** o **Abrir bosque (Forest_01)**.
2. Pulsa Play (con Multiplayer Play Mode para varios jugadores).

Para generar un ejecutable en `Builds/Windows/`: **SOMETHING WAITS → Compilar juego para Windows**. Con las ayudas de desarrollo, en `Builds/Pruebas/`: **Compilar versión de pruebas (con F4)**.

Las salas usan Epic Online Services y sus claves no están en el repositorio: hay que tener la carpeta `Assets/StreamingAssets/EOS`. Sin ella el juego abre, pero solo se puede jugar solo.

### Controles
Se pueden cambiar en **Opciones → Controles**; estos son los de fábrica.

| Tecla | Acción |
|---|---|
| WASD · ratón | Moverse · mirar |
| Mayús · C | Correr · agacharse |
| E | Interactuar · reanimar a un compañero · esconderse y salir |
| Clic izquierdo · derecho | Usar el objeto elegido · apuntar |
| 1–4 · rueda del ratón · G | Elegir objeto · cambiar de objeto · soltarlo |
| F · R | Linterna · cambiar batería |
| Q · H | Habilidad del personaje · mostrar u ocultar qué hace |
| Esc | Pausa y opciones |
| F2 · F3 | Ver los ruidos · ver qué percibe la criatura (solo el anfitrión) |
| F4 | Prueba: uno de cada objeto en el suelo delante de ti (solo el anfitrión; en Unity y en la versión de pruebas) |

## Cómo está hecho
- **Mapas:** los genera código propio del proyecto.
- **Personajes, criaturas, árboles y vehículos:** en Blender, con los scripts de [`ArtSource/`](ArtSource/). Las manos parten de la malla CC0 de MPFB/MakeHuman.
- **De terceros:** fotos de corteza, hojas y suelo de Poly Haven y grabaciones de cerdos de Freesound, todas CC0.
- **Procedencia de todo:** [audio](Docs/AUDIO_SOURCES.md) · [texturas](Docs/TEXTURE_SOURCES.md) · [interfaz](Docs/UI_SOURCES.md).

## Requisitos
- Unity 6000.6.2f1
- Git + Git LFS (`git lfs install` antes de clonar)

## Compilar y ejecutar tests (con el Editor cerrado)
```powershell
powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1
```

## Documentación
- [Registro de decisiones](Docs/DECISIONS.md) ← fuente única de verdad
- [GDD](Docs/GDD.md) · [Alcance](Docs/SCOPE.md)
- [Fase 1](Docs/PHASE1_PROTOTYPE.md) · [Informe de la Fase 1](Docs/handoff/REPORT_CHATGPT_003.md)
- [Fase 2](Docs/PHASE2_CREATURE.md) · [Informe de la Fase 2](Docs/handoff/REPORT_CHATGPT_004.md)
- [Fase 3](Docs/PHASE3_GAMEPLAY.md) · [Personajes 3D](Docs/CHARACTER_3D_PIPELINE.md) · [Criaturas 3D](Docs/CREATURE_3D_PIPELINE.md)
- [Mapa del bosque](Docs/design/MAPA_BOSQUE.md) · [Historia](Docs/design/LORE.md) (destripa la trama)
- [Criaturas](Docs/design/CREATURES.md) · [Roles](Docs/design/ROLES.md) · [Audio y comunicación](Docs/design/AUDIO_COMMUNICATION.md)
- [Diseño técnico](Docs/TECHNICAL_DESIGN.md) · [ADRs](Docs/decisions/) · [Plan de pruebas](Docs/TEST_PLAN.md)
- [Flujo de trabajo con IAs](Docs/AI_WORKFLOW.md)
