# SOMETHING WAITS / ALGO TE ESPERA

*"You taught it how to find you."*

Juego de terror cooperativo en primera persona (1–6 jugadores) para PC, desarrollado en Unity 6000.6.2f1 (URP) con Netcode for GameObjects.

![Pasillo del laboratorio sin energía, iluminado por la linterna](Docs/images/portada_pasillo.jpg)

## Estado
**Fases 1 (prototipo en red) y 2 (primera criatura): implementadas**, pendientes de sus pruebas manuales ([Fase 1](Docs/PHASE1_PROTOTYPE.md), [Fase 2](Docs/PHASE2_CREATURE.md)).

Ya se puede jugar una misión completa: autorizar la entrada, encontrar el fusible, arrancar el generador, poner en marcha los tres sistemas del nivel, cruzar contención, llamar al ascensor y escapar todos juntos, mientras algo os busca por el ruido, el olor y la luz.

## Capturas

### Menú y escondites
| ![Menú de inicio](Docs/images/menu.jpg) | ![Opciones gráficas](Docs/images/opciones.jpg) |
| --- | --- |
| Menú de inicio | Opciones de gráficos, sonido y controles |
| ![Dentro de una taquilla](Docs/images/escondido.jpg) | ![Dormitorios](Docs/images/dormitorios.jpg) |
| Escondido en una taquilla | Dormitorios |

### No estáis solos
| ![Algo viene por el pasillo](Docs/images/criatura_pasillo.jpg) | ![El golpe](Docs/images/criatura_golpe.jpg) |
| --- | --- |
| Algo viene por el pasillo | Demasiado cerca |
| ![Derribado](Docs/images/derribado.jpg) | ![Derrota](Docs/images/derrota.jpg) |
| Un compañero te está reanimando | Si caéis todos |
| ![El Huésped](Docs/images/huesped_pasillo.jpg) | ![Su cara](Docs/images/huesped_cara.jpg) |
| «Mi amigo», lo llaman en los dibujos | No te acerques |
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

### Partida de 6 jugadores
Capturas de una prueba automática con seis procesos del juego en el mismo equipo.

| ![Cruzando contención](Docs/images/partida_contencion.jpg) | ![Reunidos en el ascensor](Docs/images/partida_ascensor.jpg) |
| --- | --- |
| Cruzando contención | Reunidos en el ascensor |

### Personaje y final de misión
| ![Personaje en reposo](Docs/images/personaje.jpg) | ![Personaje corriendo](Docs/images/personaje_correr.jpg) |
| --- | --- |
| Traje de exploración | Animación de carrera |

![Pantalla de extracción completada](Docs/images/final.jpg)

El arte es original y está generado por código propio. Es una propuesta de prototipo, no el estilo definitivo.

## Cómo jugar
1. Abre el proyecto en Unity y elige **SOMETHING WAITS → Abrir laboratorio (Lab_01)**.
2. Pulsa Play (con Multiplayer Play Mode para varios jugadores). Uno crea la partida y los demás se unen por IP.

Para generar un ejecutable en `Builds/Windows/`: **SOMETHING WAITS → Compilar juego para Windows**.

| Tecla | Acción |
|---|---|
| WASD · ratón | Moverse · mirar |
| Mayús · C | Correr · agacharse |
| E | Interactuar · reanimar a un compañero · esconderse y salir |
| 1–4 · G | Elegir objeto · soltarlo |
| F · R | Linterna · cambiar batería |
| Esc | Pausa y opciones: gráficos, sonido y controles |
| Clic | Usar el objeto elegido |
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
- [Criaturas](Docs/design/CREATURES.md) · [Roles](Docs/design/ROLES.md) · [Audio y comunicación](Docs/design/AUDIO_COMMUNICATION.md)
- [Diseño técnico](Docs/TECHNICAL_DESIGN.md) · [ADRs](Docs/decisions/) · [Plan de pruebas](Docs/TEST_PLAN.md)
- [Flujo de trabajo con IAs](Docs/AI_WORKFLOW.md)
