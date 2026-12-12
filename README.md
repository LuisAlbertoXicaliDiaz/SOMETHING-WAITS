# SOMETHING WAITS / ALGO TE ESPERA

*"You taught it how to find you."*

Juego de terror cooperativo en primera persona (1–6 jugadores) para PC, desarrollado en Unity 6000.6.2f1 (URP) con Netcode for GameObjects.

![Pasillo del laboratorio sin energía, iluminado por la linterna](Docs/images/portada_pasillo.jpg)

## Estado
**Fase 1 — Prototipo en red: implementada**, pendiente de las [pruebas manuales de cierre](Docs/PHASE1_PROTOTYPE.md). Todavía no hay criaturas: llegan en la siguiente fase.

Ya se puede jugar una misión completa: autorizar la entrada, encontrar el fusible, arrancar el generador, cruzar contención, llamar al ascensor y escapar todos juntos.

## Capturas

### El laboratorio
| ![Entrada](Docs/images/entrada.jpg) | ![Tanques del laboratorio](Docs/images/laboratorio_tanques.jpg) |
| --- | --- |
| Entrada y control de acceso | Laboratorio principal |
| ![Almacén](Docs/images/almacen.jpg) | ![Generador](Docs/images/generador.jpg) |
| Almacén | Generador con el fusible colocado |
| ![Contención](Docs/images/contencion.jpg) | ![Extracción](Docs/images/extraccion.jpg) |
| Contención | Ascensor de extracción |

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
| E | Interactuar |
| 1–4 · G | Elegir objeto · soltarlo |
| F · R | Linterna · cambiar batería |
| Esc | Liberar el ratón |
| Clic | Usar el objeto elegido |
| F2 | Ver los ruidos generados (solo el host) |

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
- [Criaturas](Docs/design/CREATURES.md) · [Roles](Docs/design/ROLES.md) · [Audio y comunicación](Docs/design/AUDIO_COMMUNICATION.md)
- [Diseño técnico](Docs/TECHNICAL_DESIGN.md) · [ADRs](Docs/decisions/) · [Plan de pruebas](Docs/TEST_PLAN.md)
- [Flujo de trabajo con IAs](Docs/AI_WORKFLOW.md)
