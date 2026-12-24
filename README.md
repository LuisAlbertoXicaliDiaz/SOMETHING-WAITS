# SOMETHING WAITS / ALGO TE ESPERA

*"You taught it how to find you."*

Juego de terror cooperativo en primera persona (1–6 jugadores) para PC, desarrollado en Unity 6000.6.2f1 (URP) con Netcode for GameObjects.

![Pasillo del laboratorio sin energía, iluminado por la linterna](Docs/images/portada_pasillo.jpg)

## Estado
**Prototipo jugable, en pruebas.** Misión completa de 1 a 6 jugadores: autorizar la entrada, arrancar el generador, poner en marcha los sistemas del nivel, cruzar contención, llamar al ascensor y escapar, mientras algo os busca por el ruido, el olor y la luz.

- **Seis criaturas** rediseñadas en Blender, cada una con su forma de cazar, su susto y sus animaciones.
- **Seis protagonistas** en 3D a elegir en el menú, con gestos propios y las manos adaptadas a cada objeto. Son solo aspecto: no cambian el juego.
- **Laboratorio ampliado** para seis: planta baja, planta alta, Muelle de carga, Bioterio y Sótano inundado.
- **Cuatro dificultades:** Fácil, Normal, Difícil y Pesadilla (salen las seis criaturas a la vez).
- **Objetivos y objetos que cambian** en cada partida, tarjetas de colores, contenedores que se abren y escondites con riesgo.
- **Mando** compatible en partida y en los menús.

**Pendiente:** prueba con varias personas en equipos distintos, medir el rendimiento de los modelos nuevos (objetivo: 60 FPS a 1080p con seis jugadores), chat de voz y Steam. El estado de cada decisión está en el [registro](Docs/DECISIONS.md).

## Criaturas

![Las seis criaturas en el juego](Docs/images/criaturas_seis.jpg)

| Criatura | Cómo caza |
|---|---|
| **Rastreador** | A cuatro patas y también por los conductos. Te encuentra por el oído, el olfato y el rastro. |
| **El Huésped** | Anda tarareando y acelera cuanto más te ve. Si te pierde, corta el paso y registra. |
| **Observador** | Solo se mueve cuando nadie lo mira. La luz de cerca lo ahuyenta. |
| **Trepador** | Acecha desde el techo y se deja caer encima. |
| **Residente** | Vive dentro de las paredes. El ruido lo atrae: primero es un bulto y después sale. |
| **Cabrío** | Se para a comer, acude a la sangre y embiste. |

## Personajes

![Los seis protagonistas](Docs/images/personajes_seis.jpg)

Técnico, Médica, Investigador, Explorador, Comunicadora y Logística.

## Capturas

### Menú y escondites
| ![Menú de inicio](Docs/images/menu.jpg) | ![Opciones gráficas](Docs/images/opciones.jpg) |
| --- | --- |
| Menú de inicio | Opciones de gráficos, sonido y controles |
| ![Dentro de una taquilla](Docs/images/escondido.jpg) | ![Dormitorios](Docs/images/dormitorios.jpg) |
| Escondido en una taquilla | Dormitorios |

### No estáis solos
| ![Derribado](Docs/images/derribado.jpg) | ![Derrota](Docs/images/derrota.jpg) |
| --- | --- |
| Un compañero te está reanimando | Si caéis todos |
| ![Quirófano](Docs/images/quirofano.jpg) | ![El nido](Docs/images/nido.jpg) |
| Planta alta: quirófano | Planta alta: el nido |

### El laboratorio
| ![Entrada](Docs/images/entrada.jpg) | ![Tanques del laboratorio](Docs/images/laboratorio_tanques.jpg) |
| --- | --- |
| Entrada y control de acceso | Laboratorio principal |
| ![Almacén](Docs/images/almacen.jpg) | ![Generador](Docs/images/generador.jpg) |
| Almacén | Generador con el fusible colocado |
| ![Contención](Docs/images/contencion.jpg) | ![Extracción](Docs/images/extraccion.jpg) |
| Contención | Ascensor de extracción |
| ![Invernadero](Docs/images/invernadero.jpg) | ![Criogenia](Docs/images/criogenia.jpg) |
| Invernadero | Criogenia |
| ![Muelle de carga](Docs/images/muelle.jpg) | ![Sótano](Docs/images/sotano.jpg) |
| Muelle de carga | Bajada al Sótano |

### Partida de 6 jugadores
Capturas de una prueba automática con seis procesos del juego en el mismo equipo.

| ![Cruzando contención](Docs/images/partida_contencion.jpg) | ![Reunidos en el ascensor](Docs/images/partida_ascensor.jpg) |
| --- | --- |
| Cruzando contención | Reunidos en el ascensor |

### Final de misión
![Pantalla de extracción completada](Docs/images/final.jpg)

Algunas capturas son de versiones anteriores del prototipo.

El laboratorio está generado por código propio. Personajes y criaturas se hacen en Blender con los scripts de [`ArtSource/`](ArtSource/); las manos parten de la malla CC0 de MPFB/MakeHuman. Procedencia del sonido y de la interfaz: [audio](Docs/AUDIO_SOURCES.md) · [interfaz](Docs/UI_SOURCES.md).

## Cómo jugar
1. Abre el proyecto en Unity y elige **SOMETHING WAITS → Abrir laboratorio (Lab_01)**.
2. Pulsa Play (con Multiplayer Play Mode para varios jugadores). Uno crea la partida y los demás se unen por IP.

Para generar un ejecutable en `Builds/Windows/`: **SOMETHING WAITS → Compilar juego para Windows**.

Las teclas se pueden cambiar en **Opciones → Controles**; estas son las de fábrica.

| Tecla | Acción |
|---|---|
| WASD · ratón | Moverse · mirar |
| Mayús · C | Correr · agacharse |
| E | Interactuar · reanimar a un compañero · esconderse y salir |
| 1–4 · G | Elegir objeto · soltarlo |
| F · R | Linterna · cambiar batería |
| Q · H | Habilidad del personaje · mostrar u ocultar qué hace |
| Esc | Pausa y opciones: gráficos, sonido y controles |
| Clic | Usar el objeto elegido |
| Rueda del ratón | Cambiar de objeto |
| F2 · F3 | Ver los ruidos · ver qué percibe la criatura (solo el host) |
| F4 | Prueba: uno de cada objeto en el suelo delante de ti (solo el host; editor y versiones de desarrollo) |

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
- [Criaturas](Docs/design/CREATURES.md) · [Roles](Docs/design/ROLES.md) · [Audio y comunicación](Docs/design/AUDIO_COMMUNICATION.md)
- [Diseño técnico](Docs/TECHNICAL_DESIGN.md) · [ADRs](Docs/decisions/) · [Plan de pruebas](Docs/TEST_PLAN.md)
- [Flujo de trabajo con IAs](Docs/AI_WORKFLOW.md)
