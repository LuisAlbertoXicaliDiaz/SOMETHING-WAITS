# SOMETHING WAITS / ALGO TE ESPERA

*"You taught it how to find you."*

Juego de terror cooperativo en primera persona (1–6 jugadores) para PC, desarrollado en Unity 6000.6.2f1 (URP) con Netcode for GameObjects.

![Pantalla de inicio: el mono de cuerda bajo un farol, en el bosque](Docs/images/menu.jpg)

[Lo nuevo](#lo-nuevo) · [Mapas](#mapas) · [Criaturas](#criaturas) · [Personajes](#personajes) · [Capturas](#capturas) · [Cómo jugar](#cómo-jugar) · [Documentación](#documentación)

## Estado
**Prototipo jugable (Beta 2.0), en pruebas.** Dos mapas completos, de 1 a 6 jugadores: entrar, cumplir la misión y salir vivos mientras algo os busca por el ruido, el olor y la luz.

- **Dos mapas:** el laboratorio subterráneo y el bosque ampliado.
- **Ocho criaturas**, cada una con su forma de cazar, su susto y sus animaciones: una solo sale en el bosque y otra vive en el Bioterio del laboratorio.
- **Ocho personajes** con habilidad, ventaja, límite e historia propios. No se repiten dentro del equipo.
- **Cuatro dificultades:** Fácil, Normal, Difícil y Pesadilla, con todas las criaturas del mapa a la vez.
- **Salas con código** de seis letras y números por Epic Online Services, sin exponer IP ni puerto; sin internet se puede jugar solo.
- **Partidas distintas:** cambian los objetos, las puertas cerradas, las salas sin luz y parte de los objetivos.
- **Más de 70 notas y dos cintas VHS** que cuentan qué pasó en cada sitio.
- **Mando completo** (Xbox y PlayStation) en partida y en todos los menús, incluida la escritura de nombres y códigos, además de teclas configurables.
- **Optimizado para gráficas integradas**, con nivel gráfico «Muy bajo» y detección automática de equipo.

**Pendiente:** medir el rendimiento en el portátil con gráfica integrada y con seis jugadores a la vez (objetivo: 60 FPS a 1080p), pruebas largas de salas con código entre dos PC, probar en partida los últimos ajustes (Dogdi, comedor, bombas de achique, misiones, HUD de acciones y mandos), chat de voz y Steam. La trama de las notas y cintas es provisional. El estado de cada decisión está en el [registro](Docs/DECISIONS.md).

## Lo nuevo

**Salas con código, mandos y sala previa**
- **Salas con código (Epic Online Services):** se crea una sala y se entra con seis letras y números en un casete animado, con copiar/pegar y sin IP ni puerto a la vista.
- **Mandos en todos los menús:** navegación completa con mando de Xbox o PlayStation, escritura de nombre y código, y cambio de ficha con LB/RB o L1/R1.
- **Sala previa pulida:** un solo marco naranja, nadie empieza marcado como LISTO y B / Círculo suelta el personaje.

**Criaturas**
- **Dogdi (The Hound)**, octava criatura, siempre presente en el laboratorio (sin ocupar plaza del límite de dos): vive en el Bioterio, acecha a oscuras con ojos y sonrisa rojos, ladra, se lanza y ataca aunque lo alumbren. Su celda con candado blindado guarda al cuidador, la credencial y su diario. Voz hecha con grabaciones reales CC0.
- **El Carnicero**, solo en el bosque, con voz a partir de grabaciones de cerdos reales CC0.
- Las criaturas que acechan también atacan **a oscuras** y los cuerpos de los tubos de Criogenia están rehechos.

**Mapas, objetos y cinemáticas**
- **Bosque ampliado (116 × 75 m, 18 edificios):** cinco cabañas nuevas al oeste, **tres generadores** portátiles que atraen a las criaturas al encenderlos, lago que se cruza a pie y viento que mueve abetos y helechos.
- **Nuevo final del bosque en camioneta:** en lugar del teleférico (ahora tapiado), se levanta la barrera de la carretera y se escapa en la camioneta de llegada, con cinemática propia y motor de grabaciones reales CC0.
- **Cintas VHS en el bosque:** dos grabaciones («Bienvenida» y «Noche del cierre», sobre el Programa VIGIL) rodadas con once empleados propios y brazos animados en Blender, reproducibles en el televisor del Archivo y a pantalla completa.
- **Comedor del Bioterio en Blender:** dispensador nuevo con caída real de pienso; conserva la sirena que atrae y entretiene a las criaturas.
- **Bombas de achique en Blender y audio real:** bombas y cuadro del sótano rehechos en Blender con volantes que giran al vaciar el agua; válvula y ascensor con grabaciones reales CC0 de BigSoundBank.
- **Cinemáticas rehechas y presentación:** nuevas intros del laboratorio y el bosque (sin cámaras de vigilancia, con el grupo llevando sus linternas), icono propio del ejecutable y pantalla de presentación al abrir el juego.

**Interfaz y rendimiento**
- **Misiones claras y HUD de acciones:** misiones en tres pasos con qué falta y por qué importa (sin revelar ubicaciones), y emblemas grandes con arco al abrir candados o reanimar a un compañero (visibles también para quien está derribado).
- **Parte de extracción completada** a juego con el parte de derrota, con sellos «Regresó» / «No regresó» y estadísticas en palotes.
- **Optimización para equipos sin gráfica dedicada:** GPU Resident Drawer desactivado, mallas de sombra propias, Mesh LOD, recorte por niebla en el bosque, nivel «Muy bajo», detección de integradas, sincronía vertical adaptable y contador con FPS y milisegundos de CPU y GPU ([Rendimiento](Docs/RENDIMIENTO.md)).

## Mapas

### El laboratorio (Instalación 04)
Planta baja, planta alta con ala oeste (Celdas de pacientes, Terapia y Archivo médico), Muelle de carga, Bioterio y Sótano inundado.

**Misión:** conseguir los pases de Dirección (incluida la credencial guardada en la celda con candado del Bioterio), devolver la energía con los generadores, poner en marcha los sistemas del nivel, cruzar contención, llamar al ascensor y escapar.

| ![Celda de Dogdi en el Bioterio](Docs/images/dogdi_celda.jpg) | ![Dogdi acechando a oscuras](Docs/images/dogdi_ojos.jpg) |
| --- | --- |
| Celda con candado en el Bioterio | Ojos y sonrisa rojos en la oscuridad del Bioterio |
| ![Comedor del Bioterio](Docs/images/comedor_bioterio.jpg) | ![Sala de terapia en el ala oeste](Docs/images/ala_oeste_terapia.jpg) |
| Comedor del Bioterio con caída de pienso | Planta alta: sala de terapia en el ala oeste |
| ![Bombas de achique en Blender](Docs/images/bombas_achique.jpg) | ![Cuadro de achique del sótano](Docs/images/cuadro_achique.jpg) |
| Bombas de achique del sótano, con volantes giratorios | Cuadro de control de achique en el sótano |

### El bosque (Estación Forestal 02)
Un recinto vallado de unos 116 × 75 m en una sola planta, con dieciocho edificios pequeños unidos por senderos en anillo (incluida la colonia de cinco cabañas al oeste), un lago que se puede vadear, una antena y una torre de vigilancia. Hay niebla densa, viento en los árboles, chaparrones e interiores a oscuras.

**Misión:** abrir la verja, reunir **seis muestras del 07** (una por zona y en un sitio distinto cada vez), encender **tres generadores** repartidos por el recinto, levantar la barrera de la carretera y escapar en la **camioneta**.

Además, dos **cintas VHS** escondidas por el mapa se pueden ver en el televisor del Archivo de la Estación.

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
| ![Colonia de cabañas del oeste](Docs/images/bosque_colonia.jpg) | ![Generador del bosque](Docs/images/bosque_generador.jpg) |
| La colonia de cabañas nuevas al oeste | Generador portátil en el bosque |
| ![Huida en camioneta por la barrera](Docs/images/bosque_huida_barrera.jpg) | ![Persecución en la huida del bosque](Docs/images/bosque_camioneta.jpg) |
| Salida en camioneta por la barrera de la carretera | Cinemática final: huida por la carretera |
| ![Cinta VHS del Programa VIGIL](Docs/images/vhs_bienvenida.jpg) | ![Una muestra del 07](Docs/images/bosque_muestra.jpg) |
| Cinta VHS «Bienvenida» (Programa VIGIL) | Una muestra del 07 |
| ![Torre de vigilancia](Docs/images/torre.jpg) | ![Caseta de la torre](Docs/images/torre_caseta.jpg) |
| La torre de vigilancia | La caseta, con la mesa del buscador de incendios |
| ![Acampada](Docs/images/bosque_acampada.jpg) | ![Muelle del lago](Docs/images/bosque_muelle.jpg) |
| La acampada | El muelle del lago (el agua se puede cruzar a pie) |
| ![Matadero abandonado](Docs/images/bosque_matadero.jpg) | ![Calavera en una estaca](Docs/images/bosque_calavera.jpg) |
| El matadero abandonado | Alguien ha dejado avisos |

Las dos imágenes de la torre son vistas del editor: en partida está más oscuro.

## Criaturas

> Esta sección muestra a las criaturas enteras y cuenta cómo cazan. En el juego solo se ve un trozo de cada una; sáltatela si quieres descubrirlas jugando.

<details>
<summary><b>Ver las ocho criaturas</b></summary>

![Las ocho criaturas en el juego](Docs/images/criaturas_ocho.jpg)

| Criatura | En el menú | Cómo caza |
|---|---|---|
| **Rastreador** | The Stalker | A cuatro patas y también por los conductos. Te encuentra por el oído, el olfato y el rastro. |
| **El Huésped** | The Guest | Anda tarareando y acelera cuanto más te ve. Si te pierde, corta el paso y registra. |
| **Observador** | The Watcher | Solo se mueve cuando nadie lo mira. La luz de cerca lo ahuyenta; a oscuras acaba avanzando. |
| **Trepador** | The Crawler | Acecha desde el techo y se deja caer encima. |
| **Residente** | The Dweller | Vive dentro de las paredes. El ruido lo atrae: primero es un bulto y después sale. |
| **Cabrío** | The Ram | Se para a comer, acude a la sangre y embiste. |
| **El Carnicero** *(solo bosque)* | The Butcher | Ronda despacio, hozando y arrastrando una cadena. No distingue lo que está quieto y a oscuras; si te descubre, se pone de pie. |
| **Dogdi** *(solo laboratorio)* | The Hound | Vive en el Bioterio y está en todas las partidas del laboratorio. Acecha a oscuras con ojos y sonrisa rojos, ladra, salta y ataca aunque lo alumbren; guarda su celda con candado. |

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

### Menús, salas y partida
| ![Crear partida](Docs/images/crear_partida.jpg) | ![Unirse con código](Docs/images/salas_codigo.jpg) |
| --- | --- |
| Crear partida: mapa, dificultad, salas con código y expediente con The Hound | Unirse con código de seis signos en el casete |
| ![Sala previa con código](Docs/images/sala_previa.jpg) | ![Crear partida en Pesadilla con mando](Docs/images/mando_crear.jpg) |
| Sala previa con el código de sala y selección de personaje | Navegación con mando en modo Pesadilla |
| ![HUD de misiones](Docs/images/hud_misiones.jpg) | ![HUD de abrir candado](Docs/images/hud_candado.jpg) |
| Nuevo HUD de misiones, vida, linterna y contador FPS/CPU/GPU | HUD de acción con arco al abrir el candado de la celda |
| ![HUD de reanimación](Docs/images/hud_reanimar.jpg) | ![Parte de extracción completada](Docs/images/extraccion_parte.jpg) |
| HUD de acción al reanimar a un compañero | Extracción completada: parte de incidente sellado |
| ![Siluetas de los compañeros](Docs/images/siluetas.jpg) | ![Teclado de la caja fuerte](Docs/images/caja_fuerte.jpg) |
| La habilidad de Valeria y el HUD | La caja fuerte |
| ![Dentro de una taquilla](Docs/images/escondido.jpg) | ![Compuerta del sótano](Docs/images/compuerta.jpg) |
| Escondido en una taquilla | La compuerta del sótano, ya sin agua |
| ![Opciones con mando](Docs/images/opciones.jpg) | ![Derrota](Docs/images/derrota.jpg) |
| Opciones de gráficos, sonido, controles y créditos | Si caéis todos |
| ![Pantalla de carga del bosque](Docs/images/carga_bosque.jpg) | ![En equipo en el ascensor](Docs/images/partida_ascensor.jpg) |
| Pantalla de carga | Reunidos en el ascensor (prueba automática con seis jugadores) |

### Otras salas del laboratorio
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

Las capturas de «Otras salas del laboratorio» y «Reunidos en el ascensor» son de versiones anteriores del prototipo.

## Cómo jugar

### Con el ejecutable (Windows)
1. Descarga el `.rar` de la versión más reciente en [Releases](https://github.com/LuisAlbertoXicaliDiaz/SOMETHING-WAITS/releases) y descomprímelo entero.
2. Abre el juego. Uno elige **Crear partida → Crear sala** y dice en voz alta o copia el **código de seis letras y números** de su cinta; los demás lo escriben o lo pegan en **Unirse a una partida**.

Las salas con código están desde la **v0.4.0**. En las anteriores se entra con la IP de quien crea la partida y el puerto 7777.

Todos necesitan **la misma versión** e internet. Funciona entre casas distintas sin tocar el router ni tener cuenta de Epic. Sin internet se puede jugar solo. Si las salas no arrancan, instala **Instalar si fallan las salas - Visual C++.exe**, que viene en la misma carpeta.

### Desde Unity
1. Abre el proyecto y elige **SOMETHING WAITS → Abrir laboratorio (Lab_01)** o **Abrir bosque (Forest_01)**.
2. Pulsa Play (con Multiplayer Play Mode para varios jugadores).

Para generar un ejecutable en `Builds/Windows/`: **SOMETHING WAITS → Compilar juego para Windows**. Con las ayudas de desarrollo, en `Builds/Pruebas/`: **Compilar versión de pruebas (con F4)**. **Compilar con modo Dios (F5, no repartir)** hace el `.exe` normal, pero quien crea la partida puede pulsar F5.

Las salas usan Epic Online Services y sus claves no están en el repositorio: hay que tener la carpeta `Assets/StreamingAssets/EOS`. Sin ella el juego abre, pero solo se puede jugar solo.

### Controles
Se pueden cambiar en **Opciones → Controles**; estos son los de fábrica (también funciona con mando de Xbox o PlayStation en partida y en todos los menús).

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
- **Personajes, criaturas, árboles, vehículos y maquinaria (bombas de achique, comedor, televisor, cintas):** en Blender, con los scripts de [`ArtSource/`](ArtSource/). Las manos parten de la malla CC0 de MPFB/MakeHuman.
- **De terceros:** fotos de corteza, hojas y suelo de Poly Haven; grabaciones de animales de Freesound (El Carnicero y Dogdi) y grabaciones de BigSoundBank (Cabrío, camioneta, bombas de achique y ascensor), todas CC0.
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
- [Mapa del bosque](Docs/design/MAPA_BOSQUE.md) · [Dogdi (The Hound)](Docs/design/DOGDI.md) · [Historia](Docs/design/LORE.md) (destripa la trama)
- [Criaturas](Docs/design/CREATURES.md) · [Roles](Docs/design/ROLES.md) · [Audio y comunicación](Docs/design/AUDIO_COMMUNICATION.md)
- [Rendimiento](Docs/RENDIMIENTO.md) · [Diseño técnico](Docs/TECHNICAL_DESIGN.md) · [ADRs](Docs/decisions/) · [Plan de pruebas](Docs/TEST_PLAN.md)
- [Flujo de trabajo con IAs](Docs/AI_WORKFLOW.md)
