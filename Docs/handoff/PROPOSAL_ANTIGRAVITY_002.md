# Recomendación técnica de animaciones y VFX — SOMETHING WAITS

- **Documento:** `Docs/handoff/PROPOSAL_ANTIGRAVITY_002.md`
- **Autor:** Antigravity (colaborador de diseño técnico)
- **Destinatario:** Responsable del proyecto y Claude Code (integrador)
- **Rama de trabajo:** `gemini/pruebas`
- **Estado:** Abierto · **Recomendación técnica (sin implementar ni descargar recursos)**
- **Fuente de verdad:** [`Docs/DECISIONS.md`](../DECISIONS.md) · [`Docs/AI_WORKFLOW.md`](../AI_WORKFLOW.md)

> **Convención de honestidad:** este documento separa en todo momento **hechos comprobados** en el repositorio, **recomendaciones** de diseño/ingeniería y **asuntos pendientes o no verificados**. No se ha modificado ningún prefab, script, escena ni paquete.

---

## 1. Diagnóstico del sistema actual (hechos comprobados)

### 1.1 Rig y prefab del jugador (`Player.prefab`)
Comprobado en `Assets/_Project/Prefabs/Players/Player.prefab`, `Assets/_Project/Code/DebugTools/Editor/PrototypeAssetBuilder.cs`, `Assets/_Project/Code/DebugTools/Editor/Art/CharacterFactory.cs`, `Assets/_Project/Code/Players/Visuals/CharacterAnimator.cs` y `Assets/_Project/Code/Players/Visuals/HandRig.cs`:

- **Confirmación de rig:** el jugador **NO usa un rig Humanoid de Unity** (no tiene componente `Animator` ni `Avatar`).
- **Esqueleto propio generado por código:** `CharacterFactory.Build` crea una jerarquía propia de **17 huesos** (`CharacterBone`: `Hips, Spine, Chest, Neck, Head`, 3 huesos por brazo sin clavículas ni dedos, y 3 huesos por pierna sin dedos de pie) sobre una malla `SkinnedMeshRenderer` esculpida mediante SDF (`SdfSculpt` → `Assets/_Project/Art/Models/Character.asset`, dividida en `Body` y `Accent`). Altura en reposo: `1.80 m`.
- **Primera persona vs. tercera persona:** `PlayerCameraRig` oculta `Body` y `Accent` al propietario (`hideForOwner`). En primera persona el propietario solo ve `firstPersonArm` (brazo derecho procedural bajo `HandRig`) + la linterna + el objeto de la mano izquierda (`CarriedItemVisuals` / `HeldItemVisuals`). Los demás jugadores ven el cuerpo animado por `CharacterAnimator`.

### 1.2 Qué hace y qué estados ya cubre `CharacterAnimator`
`CharacterAnimator` calcula todas las poses en `LateUpdate` usando únicamente datos ya replicados (`PlayerMotor`, `PlayerFlashlight`, `HandRig`, `PlayerInteractor`, `PlayerVitals`, `PlayerHiding`) e IK analítica de dos huesos (`Solve`):

| Estado / comportamiento | Cubierto actualmente | Cómo funciona en código |
|---|---|---|
| Reposo (*idle*) | **Sí** | Respiración sinusoidal, leve desplazamiento de peso y giro de cabeza por Perlin Noise |
| Caminar y correr omnidireccionales | **Sí** | Ciclo de zancada con apoyo fijo del pie (sin patinar), inclinación de tronco e inercia (`Inertia`), pasos en giro parado (`turnStep`) y audio de pasos (`Footstep`) |
| Agacharse | **Sí** | Baja cadera (`-0.60 m`), inclina tronco (`+34°`) y acorta zancada (`1.0 m`) |
| Inclinación de mirada | **Sí** | Reparte `motor.AimPitch` entre `Spine`, `Chest`, `Neck` y `Head` |
| Sostener linterna (mano derecha) | **Sí** | IK del brazo derecho hacia `HandRig.Grip` (con retracción ante paredes) |
| Sostener objeto (mano izquierda) | **Sí** | IK del brazo izquierdo hacia `HandRig.ItemGrip` (`carryAt`) |
| Cambiar batería de linterna | **Sí** | Cuando `flashlight.IsRecharging`, la mano izquierda oscila sobre la mano derecha |
| Gesto breve de usar / interactuar | **Sí** | `PlayUse()` (disparado por `interactor.RemoteUsed`) extiende el brazo izquierdo `0.7 s` hacia delante |
| Entrar / salir de escondites | **Sí** | `PoseEntering` para taquilla/contenedor (tira de puerta/tapa y se encoge; sube rodillas en contenedor); bajo cama/catre usa cuerpo a tierra (`crawling`) |
| Reanimar a un compañero | **Sí** | `PoseHelping`: arrodillado mirando al herido (`ReviverId`), empujando con ambas manos a ritmo sinusoidal |
| Derribado / arrastrarse boca abajo | **Sí** | `PoseDowned`: cuerpo horizontal en el suelo, tirando alternativamente con los antebrazos al avanzar |
| **Herido / cojeando / encorvado tras reanimar** | **No** | No existe estado ni pose de herido |
| **Abrir puertas con contacto en manilla** | **No** | Solo dispara el gesto genérico corto `PlayUse()` |
| **Apuntar / usar equipo nuevo** (taser, pistola de dardos, cámara nocturna, walkie-talkie, herramientas) | **No** | Solo contempla `HandRig.Grip` (linterna) y `ItemGrip` genérico |
| **Reacción a *screamer* de captura / muerte física** | **No** | En muerte (`IsDead`) solo detiene la respiración en `PoseDowned` |
| **6 personajes diferenciados (4H / 2M)** | **No** | Todos comparten el mismo modelo de traje/casco diferenciado solo por color (`Accent`) |

### 1.3 Rig actual de las criaturas (hechos comprobados)
Ninguna de las criaturas del repositorio usa `Animator` ni rig Humanoid de Unity. Todas se esculpen con `SdfSculpt` y se animan con scripts propios:
- **Rastreador** (`TrackerFactory` / `TrackerAnimator`): **cuadrúpedo** de 19 huesos, brazos muy largos, hombros más altos que la cadera y mandíbula descolgada.
- **Trepador** (`ClimberFactory` / `ClimberAnimator`): **cuadrúpedo** a cuatro patas de 19 huesos con mejillas móviles (`CheekLeft`/`CheekRight`) para boca vertical, diseñado para navegar paredes y techos (ADR-0008).
- **Observador** (`ObserverFactory` / `ObserverAnimator`): **bípedo** altísimo y delgado (21+ huesos fijos) cuya cara se abre en dos postigos revelando un ojo central.
- **El Huésped** (`GuestFactory` / `GuestAnimator`): **bípedo** altísimo con bata blanca larga hasta el suelo y mandíbula descolgada.
- **Residente** (`ResidentFactory` / `ResidentAnimator`): **bípedo jorobado extremadamente asimétrico** (18 huesos: brazo derecho gigante que arrastra el puño, brazo izquierdo consumido, restos del edificio en la espalda).
- **El Cabrío** (`GoatFactory` / `GoatAnimator`, **prototipo actual en código, todavía fuera de `K-01` oficial en `DECISIONS.md`**): **bípedo digitígrado** (18 huesos con patas traseras de cabra y manos larguísimas).

---

## 2. Matriz de animaciones necesarias — Jugadores

Pensada para un **rig Humanoid estándar de Unity** compartido por los 6 personajes (4 hombres y 2 mujeres con *Avatar Humanoid* propio por modelo, reutilizando un único `AnimatorController`).

| Categoría | Estado / acción | Tipo de clip | Capa / mezcla recomendada | Prioridad |
|---|---|---|---|---|
| **Locomoción base** | Reposo tenso (*Idle*) + giros en el sitio (Izq / Der) | Loop + 1-shot | Capa Base (Blend Tree 2D) | Alta |
| **Locomoción base** | Caminar en 8 direcciones (`3.2 m/s` en prototipo) | Loop (*In-Place*) | Capa Base (Blend Tree 2D) | Alta |
| **Locomoción base** | Correr / sprint en 5–8 direcciones (`5.2 m/s`) | Loop (*In-Place*) | Capa Base (Blend Tree 2D) | Alta |
| **Sigilo / conductos** | Agachado quieto + caminar agachado omnidireccional (`1.8 m/s`) | Loop (*In-Place*) | Capa Base (Blend Tree agachado) | Alta |
| **Estado herido** | Reposo herido encorvado + caminar cojeando / lento (tras reanimar) | Loop (*In-Place*) | Capa Base (variante de Blend Tree cuando `IsWounded`) | Alta |
| **Derribo y dardo** | Caer al suelo + derribado quieto + **arrastrarse lento** (derribado o afectado por dardo 12 s) | Transición + Loop | Capa Base (override cuerpo completo) | Alta |
| **Rescate** | Arrodillarse + reanimar a un compañero (ciclo continuo) + levantarse | Transición + Loop | Capa Base (cuerpo completo) | Alta |
| **Escondites** | Entrar y salir de taquilla / contenedor / bajo catre | 1-shot o poses dirigidas | Capa Base (o mantener IK dirigida por `HidingSpot`) | Media |
| **Interacción** | Abrir puerta (empujar / tirar suavemente o rápido) | 1-shot | Capa Superior (*UpperBody AvatarMask*) | Media |
| **Interacción** | Recoger objeto (mesa / suelo), pulsar consola, insertar fusible, arrancar generador | 1-shot | Capa Superior (*UpperBody Mask*) | Alta |
| **Equipo (mano derecha / ambas)** | Sostener y apuntar linterna + cambiar batería (3 s) | Pose + 1-shot | Capa Superior + IK ligero hacia `HandRig.Grip` | Alta |
| **Equipo nuevo (borrador)** | Sostener/usar **herramientas** (desarmador, palanca), **cámara nocturna** (a los ojos), **taser** / **pistola de dardos** (apuntar y disparar), **walkie-talkie** (mano a la boca al transmitir) | Poses aditivas + 1-shot | Capa Superior (*UpperBody Mask*) | Media (por fases) |
| **Captura / muerte** | Reacción de agarre (tercera persona visible para compañeros) + caer muerto | 1-shot | Capa Base | Media |

> **Nota sobre primera persona:** la vista en primera persona conviene mantenerla como **brazos/equipo de cámara desacoplados** (evolucionando `HandRig` + `HeldItemVisuals`), porque las animaciones de tercera persona rara vez encuadran bien frente a la cámara en 1.ª persona y generan mareo o *clipping*.

---

## 3. Matriz de animaciones — Criaturas (separada, respetando anatomía real)

> **Principio clave:** **NO** asumir que el retargeting Humanoid de Unity sirve para todas las criaturas. Forzar animaciones humanas en cuerpos cuadrúpedos, asimétricos o digitígrados produce articulaciones rotas y peor resultado que la animación procedural actual.

| Criatura | Estado en `DECISIONS.md` | Anatomía actual | ¿Sirve rig Humanoid estándar? | Estrategia recomendada | Animaciones / estados clave necesarios |
|---|---|---|---|---|---|
| **Rastreador** | Aprobada (`K-01`) | Cuadrúpedo demacrado, brazos largos, mandíbula suelta | **No** (es cuadrúpedo) | **Rig Generic** con clips a cuatro patas hechos/adaptados en Blender o **híbrido** (clips Generic + IK de pies/cabeza) | Acecho bajo, trote/galope cuadrúpedo, olfatear/investigar rastro, forzar puerta, aturdido/caído (dardo 10 s / taser), captura (*screamer*) |
| **Trepador** | Aprobada (`K-01`) | Cuadrúpedo a cuatro patas + boca vertical, trepa paredes y techos | **No** (cuadrúpedo + Red de Escalada ADR-0008) | **Rig Generic + IK procedural sobre superficies** (pared/techo/esquina) y clips cortos de boca/salto/emboscada | Caminar en suelo/pared/techo, pausa acechando en techo, entrar/salir de conducto, salto/emboscada, aturdido (caer de superficie), captura |
| **Observador** | Aprobada (`K-01`) | Bípedo altísimo y delgado + 2 postigos faciales con ojo interno | **Parcial** (solo torso/piernas; cara requiere huesos extra) | **Humanoid + capa aditiva / código** para los postigos faciales y cuello, o **Generic** limpio para controlar proporciones extremas | Quietud antinatural (espiando), deslizarse/caminar lento y rígido, inclinación de cabeza/torso al vigilar, apertura facial al atacar, retroceso ante luz/taser, aturdido |
| **El Huésped** | Aprobada (`K-01`) | Bípedo altísimo con bata larga hasta el suelo y mandíbula descolgada | **Parcial** (cuerpo sí; bata larga y mandíbula requieren capa propia) | **Humanoid** para locomoción bípeda pausada + simulación/huesos propios para falda de bata y mandíbula | Reposo inmóvil, caminar lento/acechante, persecución rígida, forzar puerta, aturdido/aturdimiento por taser o dardo, captura |
| **Residente** | Aprobada (`K-01`) | Bípedo jorobado **muy asimétrico** (brazo derecho gigante, izquierdo atrofiado) | **No recomendable** (la asimetría extrema rompe el retargeting Humanoid en hombros/brazos) | **Rig Generic** con animaciones específicas (o base Humanoid editada manualmente en Blender por separado) | Paso pesado arrastrando el puño derecho, golpe contundente / forzar puerta, reacción al entorno/territorio, aturdido/incapacitado (10 s), captura |
| **El Cabrío** | **Prototipo en código** (no está aún en `K-01`) | Bípedo con **patas digitígradas de cabra** y brazos muy largos | **No** en piernas (articulación trasera no humana) | Si se aprueba en `K-01`: **Rig Generic** (mantener IK o animar en Blender) | Paso pesado digitígrado, embestida/persecución, golpe con brazos largos, aturdido, captura |

> **Recordatorio de reglas:** en ninguna criatura habrá animaciones ni comportamientos de imitación de voz humana (`C-03`), y los estados de aturdimiento/captura los valida exclusivamente el host (`T-03`).

---

## 4. Clips candidatos y fuentes originales

> **Aclaración de verificación:** al no descargar paquetes durante esta tarea, los nombres internos de archivo `.fbx` dentro de cada biblioteca **no se han inspeccionado directamente** y se marcan explícitamente como **«no verificado»** hasta que el responsable o Claude descargue y verifique el archivo concreto.

### 4.1 Bibliotecas de animaciones

| Recurso | Enlace oficial | Qué cubre para *SOMETHING WAITS* | Nombres de clips candidatos (estado de verificación) |
|---|---|---|---|
| **Quaternius — Universal Animation Library (Vol. 1 y Vol. 2)** | Vol. 1: https://quaternius.itch.io/universal-animation-library · Vol. 2: https://quaternius.itch.io/universal-animation-library-2 · Web: https://quaternius.com | Rig humanoide universal (120+ clips Vol. 1, 130+ Vol. 2): locomoción 8 direcciones (*In-Place* y *Root Motion*), arrastrarse, agacharse/empujar, armas/disparo, muerte, y locomoción tipo zombi/criatura en Vol. 2 | Categorías confirmadas en página: Walk/Jog/Sprint 8 direcciones, Crawling, Pushing, Sitting, Death, Gun aiming/shooting, Zombie locomotion. **Nombres exactos de clips `.fbx`: no verificados** (comprobar dentro del zip al descargar) |
| **Adobe Mixamo** | https://www.mixamo.com | Biblioteca más completa para terror realista (exportación *FBX for Unity*, Humanoid): caminar herido, arrastrarse, agacharse, arrodillarse, abrir puertas, pulsar botones, sostener linterna/pistola y locomoción de criaturas bípedas (*Observador* / *Huésped*) | Nombres habituales en el catálogo (p. ej. *Injured Walk*, *Injured Idle*, *Crawling*, *Crouched Walking*, *Sneak Walk*, *Kneeling*, *Opening A Door*, *Button Pushing*, *Zombie Walk*, *Zombie Agonizing*): **todos marcados como «no verificado»** (Mixamo requiere inicio de sesión interactivo para confirmar títulos exactos y licencia del clip concreto) |
| **Kevin Iglesias — Human Basic Motions FREE** | Asset Store: https://assetstore.unity.com/packages/3d/animations/basic-motions-free-154271 *(enlace de ficha a confirmar en el navegador)* · Autor: https://www.keviniglesias.com | 118 archivos gratuitos (versiones masculina y femenina, *In-Place* y *Root Motion*): reposo, caminar 8 direcciones, correr 8 direcciones, sprint 5 direcciones, giros 90°/s | Categorías confirmadas en ficha: Standing Idles, Walks 8 dir (2 m/s), Runs 8 dir (4 m/s), Sprints 5 dir (6 m/s), Turn Rotations 90°/s. **No incluye agacharse, herido ni arrastrarse** en la versión gratuita. **Nombres exactos de clips: no verificados** |
| **Rokoko Free Mocap Library** | https://www.rokoko.com *(biblioteca accesible desde Rokoko Studio / web con cuenta gratuita)* | Packs gratuitos de captura de movimiento compatibles con Humanoid (locomoción, sigilo/agachado y packs de zombi) | **Nombres exactos de clips y URLs directas por pack: no verificados** (requiere cuenta y revisión de cada pack individual) |

---

## 5. Licencias y condiciones de uso (página vs. archivo concreto)

> **Limitación explícita:** en esta revisión solo se han consultado páginas y términos públicos. **No se ha inspeccionado ningún archivo `LICENSE.txt` descargado**, lo cual sigue siendo obligatorio antes de incorporar cualquier archivo al proyecto.

| Recurso | Licencia declarada en página | Archivo concreto inspeccionado | Uso comercial | Modificación | Distribución compilada en el juego | Almacenamiento de archivos fuente en repositorio Git privado |
|---|---|---|---|---|---|---|
| **Quaternius — Universal Animation Library (versión gratuita)** | **CC0 1.0 Universal** (dominio público) en `quaternius.itch.io` | **No verificado** (pendiente revisar `License.txt` del zip) | **Sí** | **Sí** | **Sí** | **Sí** (CC0 renuncia a restricciones de copia y redistribución). *(Nota: si se usa una edición de pago/Patreon con `.blend`, comprobar su licencia específica.)* |
| **Kenney — Particle Pack** | **CC0 1.0 Universal** en `https://kenney.nl/assets/particle-pack` | **No verificado** (pendiente revisar `License.txt` del zip; coherente con *Input Prompts* ya verificado) | **Sí** | **Sí** | **Sí** | **Sí** (CC0 no impone restricciones de almacenamiento ni redistribución). |
| **Adobe Mixamo** | **Adobe Terms of Use / Mixamo FAQ** (`helpx.adobe.com`) | **No verificado** (sin archivo de licencia adjunto; rige la cuenta de Adobe al descargar) | **Sí** (sin royalties, sin atribución obligatoria) | **Sí** | **Sí** (empaquetado dentro del juego compilado) | **No concluyente / requiere revisión legal:** Adobe prohíbe redistribuir archivos fuente crudos (`.fbx`). Aunque su FAQ menciona uso interno por un equipo de proyecto, **los términos formales no contienen una cláusula explícita universal sobre alojar `.fbx` crudos en repositorios Git compartidos con colaboradores o agentes externos**. No asumir permiso automático: valorar si mantenerlos fuera de Git o verificar los términos actuales de Adobe antes de subirlos. |
| **Unity Particle Pack \| Starter Assets** (`assetstore.unity.com/packages/vfx/particles/particle-pack-127325`) | **Standard Unity Asset Store EULA** (`https://unity.com/legal/as-terms`) | **No verificado** (pendiente revisar al importar) | **Sí** | **Sí** | **Sí** (integrado en el juego compilado) | **No concluyente / requiere revisión:** la EULA de Unity Asset Store prohíbe redistribuir archivos crudos y distingue licencias *Single-Entity* vs. *Multi-Entity*. **No aclara de forma incondicional que cualquier repositorio privado compartido con colaboradores externos cumpla la EULA**; comprobar quién accede al repositorio antes de commitear archivos del Asset Store. |
| **Kevin Iglesias — Human Basic Motions FREE** | **Standard Unity Asset Store EULA** (Asset Store) / licencia propia en itch.io | **No verificado** | **Sí** (según Asset Store EULA) | **Sí** | **Sí** (en juego compilado) | **Misma salvedad que arriba:** revisar la EULA vigente antes de guardar los archivos crudos en un repo compartido. |
| **Rokoko Free Mocap Library** | Licencia propia por pack / Rokoko Terms | **No verificado** | **No verificado** (varía según pack/términos vigentes) | **No verificado** | **No verificado** | **No concluyente:** no usar sin leer la licencia exacta del archivo descargado. |

---

## 6. Propuesta de VFX para el laboratorio

Se separan claramente **texturas/sprites base** (para construir sistemas ligeros y coherentes en URP) de **efectos listos para usar** y **efectos nativos sin descargas**.

### 6.1 Texturas / sprites base (recomendado como cimiento principal)
- **Recurso:** **Kenney Particle Pack** (`https://kenney.nl/assets/particle-pack`, CC0 1.0). Contiene ~80 sprites en escala de grises (nubes de humo, polvo suave, chispas, destellos, anillos, gotas) listos para teñirse y usarse con `URP/Particles/Unlit` o `URP/Particles/Lit` dentro de `ParticleSystem` (ya instalado en el proyecto).

### 6.2 Efectos listos para usar (referencia secundaria / conversión URP)
- **Recurso:** **Unity Particle Pack | Starter Assets** (`https://assetstore.unity.com/packages/vfx/particles/particle-pack-127325`, gratis bajo Unity Asset Store EULA). Incluye sistemas Shuriken ya montados de chispas, humo, vapor y electricidad. **Limitación:** fue creado para Built-in Render Pipeline; requiere convertir sus materiales a URP y revisar rendimiento/estilo para no verse demasiado "arcades" en un juego de terror sobrio.

### 6.3 Receta de VFX por necesidad del laboratorio

| Efecto | Tipo de recurso recomendado | Implementación técnica (Unity 6 URP, sin paquetes nuevos) | Uso en el laboratorio |
|---|---|---|---|
| **Polvo ambiental en haz de linterna** | Textura suave (ya existe `AirDust` + `BuildAirDust()` en `Lab_01`; mejorable con sprite suave CC0 de Kenney) | `ParticleSystem` (*Shuriken*) con `URP/Particles/Unlit` (Alpha) + *Soft Particles* | Todo el laboratorio; aumenta tensión visual al alumbrar pasillos |
| **Vapor de tuberías y fugas** | Textura de humo/vapor (Kenney CC0) | `ParticleSystem` en bucle corto con rotación aleatoria, *Size over Lifetime* creciente y `URP/Particles/Lit` (recibe luz de linternas y luces de emergencia) | Sala de Bombas (I), Conducto 2, Central (E), escaleras |
| **Chispas eléctricas** | Sprite de chispa/raya (Kenney CC0) o prefab convertido de *Unity Particle Pack* | `ParticleSystem` con `URP/Particles/Unlit` (Additive) + gravedad + colisión con el mundo (`World Collision`) + pequeña luz puntual parpadeante opcional | Generadores al arrancar/fallar, Cuadro Maestro al instalar fusible, cables rotos |
| **Taser (interrupción breve)** | Sprite de arco/destello (Kenney CC0) + `LineRenderer` procedural corto (2–4 segmentos con jitter) | `LineRenderer` + ráfaga de chispas azules/blancas (Additive) + *Bloom* de URP ya activo (`PostProcess_Lab.asset`) | Disparo del taser y chispazo breve sobre la criatura interrumpida |
| **Impacto del dardo** | Sprite de chispa/niebla sutil (Kenney CC0) + volumen de postprocesado URP | Estela fina (`TrailRenderer`) + micro-destello en impacto + en la víctima jugadora (12 s): **URP Volume local** con *Depth of Field / Vignette / Chromatic Aberration* para la visión borrosa | Pistola de dardos contra criaturas (10 s) o compañeros (12 s) |
| **Cápsulas criogénicas** | Textura de niebla fría (Kenney CC0) + Shader Graph de escarcha/condensación (ya disponible con URP) | `ParticleSystem` de vapor denso cayendo lentamente hacia el suelo alrededor de la base de cada cápsula + luz fría tenue (`Brillo_Criogenia` ya existe) | Zona K (Criogenia) y cápsulas extra; ráfaga breve de escarcha/golpe en el *easter egg* no letal |
| **Agua y cristal roto (extra)** | Sprite de gota / esquirla (Kenney CC0) | Micro-ráfaga al pisar charcos (`ScentBreaker`) o cruzar cristal roto | Refuerza visualmente los peligros ambientales del suelo |

---

## 7. Compatibilidad con Unity `6000.6.2f1` y URP `17.6.0`

### 7.1 Qué ya está instalado (comprobado en `Packages/manifest.json` y `packages-lock.json`) — **0 ADR necesarios**
- `com.unity.modules.animation` (`1.0.0`): soporta completamente `Animator`, `Avatar` Humanoid, *Humanoid Retargeting*, `AnimatorController`, *Blend Trees*, *Avatar Masks* y `Animator.OnAnimatorIK`.
- `com.unity.modules.particlesystem` (`1.0.0`): soporta el sistema de partículas *Shuriken* (ya utilizado por `BuildAirDust()`).
- `com.unity.render-pipelines.universal` (`17.6.0`) + `com.unity.shadergraph` (`17.6.0`, dependencia instalada de URP): soporta `URP/Particles/Unlit`, `URP/Particles/Lit`, *Soft Particles*, *Volumes* de postprocesado (visión nocturna, desenfoque por dardo, viñeta, *Bloom*) y shaders personalizados en Shader Graph.

### 7.2 Paquetes NO instalados que **SÍ requerirían ADR** si se decidiera usarlos
- **`com.unity.visualeffectgraph` (VFX Graph):** **no está** en `Packages/manifest.json`. Para los efectos del laboratorio (polvo, vapor, chispas, taser, dardo, criogenia) **no es necesario**; `ParticleSystem` + `LineRenderer` + Shader Graph cubren todo con menor complejidad y mejor compatibilidad en GPUs modestas (P-04 pendiente). Solo justificaría un ADR si más adelante se quieren simulaciones masivas en GPU.
- **`com.unity.animation.rigging` (Animation Rigging):** **no está** en `Packages/manifest.json`. Permitiría restricciones avanzadas de apuntado de cabeza/torso/manos sobre clips Humanoid (*Multi-Aim*, *Two-Bone IK*), pero en una primera fase puede evaluarse si basta con `Animator.OnAnimatorIK` nativo antes de proponer un ADR.

### 7.3 Incompatibilidades y limitaciones conocidas
1. **Materiales rosas en assets antiguos del Asset Store (p. ej. *Unity Particle Pack*):** sus materiales vienen con shaders *Built-in* (`Legacy Shaders/Particles/...` o `Standard`) y se ven rosas en URP hasta ejecutar *Window → Rendering → Render Pipeline Converter* o cambiar el shader manualmente a `URP/Particles/Lit` / `Unlit`.
2. **Luces en tiempo real con partículas en URP:** en URP Forward existe un límite de luces por objeto; conviene **no** añadir `Light` a cada partícula (usar *Bloom* del Volume + a lo sumo 1 luz puntual compartida por generador o cápsula).
3. **Replicación en red (`Netcode for GameObjects 2.13.2`):**
   - No usar `NetworkAnimator` por defecto sin evaluar consumo ni autoridad: en este proyecto el movimiento es *Owner-authoritative* (propuesta `T-22`) y las acciones las valida el host. Es preferible **conducir el `Animator` localmente en cada cliente a partir de los datos que ya se replican** (velocidad observada, `IsCrouching`, `AimPitch`, `IsDowned`, `ReviverId`, `ShowsTorch`, `IsRecharging`, RPC/trigger de interacción), exactamente igual que hace hoy `CharacterAnimator`, sin añadir tráfico extra ni romper la autoridad del host.
4. **Regeneración destructiva de `PrototypeAssetBuilder`:** hoy `PrototypeAssetBuilder.BuildAll()` regenera `Player.prefab` y `Character.asset` desde código; cualquier cambio hecho a mano sobre `Player.prefab` se sobrescribiría al regenerar.

---

## 8. Riesgos, coste de migración a Humanoid y secuencia recomendada

### 8.1 Riesgos principales
- **Romper `Player.prefab` y tests existentes:** múltiples tests PlayMode y `PlayerCameraRig` / `PlayerIdentity` / `HandRig` / `CharacterAnimator` dependen hoy de `Character.asset`, `bones[]`, `hideForOwner` y `CharacterAnimator.Speed`. Reemplazarlo de golpe conlleva riesgo alto de regresiones.
- **Desfase de arte (P-03 pendiente):** aún no están creados los 6 modelos humanos definitivos (4 hombres y 2 mujeres) ni decidido quién produce el arte (`DECISIONS.md` P-03). Comprar o integrar animaciones antes de tener al menos un modelo Humanoid de referencia con proporciones definitivas puede obligar a reajustar poses de manos y agarres.
- **Mezcla de estilos:** mezclar clips de Mixamo (mocap realista) con Quaternius (más estilizado) o con brazos procedurales en 1.ª persona puede notarse incoherente si no se estandariza una sola fuente principal para los jugadores.
- **Ambigüedad de licencias en repositorio compartido:** subir `.fbx` de Mixamo o packs del Asset Store a Git sin resolver la nota de §5 es un riesgo legal evitable usando primero CC0 (*Quaternius* + *Kenney*) en el prototipo.

### 8.2 Coste estimado de migrar el jugador actual a Humanoid
- **No es viable "convertir" `Character.asset` actual a Humanoid limpio:** su esqueleto de 17 huesos no tiene clavículas (`Shoulder`), manos articuladas ni T-pose/A-pose estándar con jerarquía de `Avatar`, y su malla SDF está pensada para el traje de prototipo único (no para 6 personajes 4H/2M).
- **Esfuerzo estimado (orientativo, para Claude Code + arte):**
  - **Capa de animación y código (Media — ~2 a 4 días de desarrollo + pruebas):** crear una interfaz común de presentación o componente `HumanoidCharacterAnimator` que lea las mismas fuentes que `CharacterAnimator` (`PlayerMotor`, `PlayerFlashlight`, `HandRig`, `PlayerVitals`, `PlayerHiding`), montar un `AnimatorController` con *Blend Trees* + *UpperBody Mask* + `OnAnimatorIK` para `HandRig.Grip` y `ItemGrip`, y conservar compatibilidad con tests existentes.
  - **Modelos 3D de los 6 personajes (Alta — depende de P-03):** modelado/selección, rigging Humanoid en Blender/Unity, materiales URP y validación de cámara/sombras.
  - **Criaturas (Media-Alta por criatura):** mantener rig Generic/híbrido caso por caso en lugar de forzar una migración masiva a Humanoid.

### 8.3 Secuencia recomendada de prototipo (sin romper el personaje existente)
1. **Fase A — Decisión previa (responsable + Claude):**
   - Definir si el prototipo de animaciones usará **Quaternius Universal Animation Library (CC0)** (cero fricción legal en Git) o **Mixamo** (más realismo para terror, aclarando política de almacenamiento de `.fbx`).
   - Acordar la ruta de arte para el primer modelo humanoide de prueba (1 personaje masculino o femenino con rig Humanoid limpio, en carpeta aislada `Assets/_Project/Art/Prototypes/HumanoidTest/`).
2. **Fase B — Prototipo aislado en paralelo (sin tocar `Player.prefab`):**
   - Crear una **escena de prueba aislada** (o variante `Player_HumanoidProto.prefab` no usada aún en `Lab_01`) con un `Animator` Humanoid y un `HumanoidCharacterAnimator` nuevo que consuma exactamente las mismas señales replicadas que `CharacterAnimator`.
   - Probar en local y con 2 jugadores (MPPM): caminar 8 direcciones, correr, agacharse, herido, arrastrarse, reanimar, linterna en mano derecha (`OnAnimatorIK` hacia `HandRig.Grip`) y objeto en mano izquierda.
3. **Fase C — VFX ligeros en URP (independiente del rig, bajo riesgo):**
   - Importar únicamente las texturas necesarias de **Kenney Particle Pack (CC0)** tras verificar su `License.txt` y registrarlas en un documento de fuentes.
   - Crear prefabs de `ParticleSystem` URP aislados y medibles en rendimiento para: **vapor de tuberías**, **chispas de generador**, **escarcha/vapor de cápsulas criogénicas** y **arco de taser / estela de dardo**.
4. **Fase D — Sustitución controlada (solo tras visto bueno):**
   - Una vez validado el prototipo Humanoid en red (2–6 jugadores), migrar `Player.prefab` (coordinado con Claude Code para no chocar con `PrototypeAssetBuilder`) y añadir los otros 5 modelos humanos reutilizando el mismo `AnimatorController`.
   - Para criaturas, mejorar animaciones **una por una** respetando su anatomía (primero las bípedas más compatibles si aplica, dejando `Trepador`, `Rastreador` y `Residente` con rig Generic/híbrido).
