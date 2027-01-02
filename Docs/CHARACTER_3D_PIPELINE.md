# Personajes 3D: del código a Blender — SOMETHING WAITS

> **Estado: etapa 1 (prueba técnica) hecha el 2026-12-22, a la espera de que el usuario la apruebe. Resultados en §13.** El modelado definitivo, sustituir personajes y tocar sistemas del juego **siguen sin autorizar**. El juego no ha cambiado: la prueba vive en archivos aparte.
> Fecha: 2026-12-22 · Revisado sobre `gemini/pruebas` (commit `6df952a`) y el prototipo de `C:\Proyectos\SOMETHING-WAITS-HUMANOID`.
> Las decisiones oficiales siguen en [`DECISIONS.md`](DECISIONS.md).

**Cómo leer las afirmaciones.** Lo que lleva archivo y línea está comprobado en el código. Lo marcado **[propuesta]** es recomendación. Lo marcado **[sin comprobar]** hay que probarlo antes de darlo por bueno. Las rutas de código parten de `Assets/_Project/Code/`.

## 0. Resumen

1. Hoy hay **dos** personajes, técnico y técnica, esculpidos por código. No son seis, ni están ligados a un rol.
2. Cada uno pesa unos **162.000 triángulos y 11–12 materiales**. Unos modelos de Blender bien hechos serían mucho más ligeros.
3. **No hay `Animator` ni clips** en el jugador. La postura se calcula en cada equipo a partir de datos ya replicados, así que cambiar el modelo **no obliga a cambiar la red**.
4. El obstáculo principal: el animador supone que todos los huesos en reposo están sin girar. Un esqueleto de Blender no cumple eso. **Conectar un FBX directamente deformaría el cuerpo.**
5. Recomendación: conservar el esqueleto y el animador actuales como «esqueleto lógico» y añadir una pieza pequeña que copie su postura al esqueleto de Blender. Decisiones técnicas en §4.2; el controlador y el animador no se tocan.
6. El usuario ya decidió lista, uso estético, caras, color y producción (§10). Las seis imágenes de referencia llegaron el 2026-12-22 (§5.5); quedan puntos por decidir y la aprobación para modelar.

## 1. Estado actual de los personajes

### 1.1 Modelos

| Qué | Dónde | Dato medido |
|---|---|---|
| Generador | `DebugTools/Editor/Art/CharacterFactory.cs` | Formas matemáticas convertidas en malla |
| Mallas | `Art/Models/Character.asset` (39 MB, Git LFS) | 5 mallas |
| Técnico | `Body` + `Accent` | 153.182 + 8.360 = **161.542 triángulos**; 10 + 1 materiales |
| Técnica | `BodyFemale` + `AccentFemale` | 156.494 + 7.344 = **163.838 triángulos**; 11 + 1 materiales |
| Brazo en primera persona | `FirstPersonArm` | 15.232 triángulos, 2 materiales; se usa dos veces |
| Prefab | `Prefabs/Players/Player.prefab` | Los dos cuerpos dentro; solo uno activo |
| LOD | — | **No existe** |

- Alturas: técnico 1,80 m; técnica 1,70 m (`CharacterFactory.cs:45`).
- Aspecto: traje ocre, correajes oscuros, casco con visor, respirador y mochila de aire. **No se ve la cara de nadie.**
- Materiales: URP/Lit con texturas de tela y metal repetidas, sin textura propia por personaje (`DebugTools/Editor/Art/LabMaterials.cs:89`).

### 1.2 Esqueleto

Son 17 huesos (`Players/Visuals/CharacterAnimator.cs:7`): cadera, columna, pecho, cuello y cabeza; y brazo, antebrazo, mano, muslo, pierna y pie a cada lado. **No hay clavículas, dedos ni punta del pie.** La mano es un puño cerrado fijo.

### 1.3 Movimiento y cámara

- `Players/Network/PlayerMotor.cs` mueve un `CharacterController` de 0,35 m de radio y 1,80 m de alto (1,10 agachado).
- Ojos a 1,65 m de pie, **iguales para todos** aunque el cuerpo mida distinto.
- Andar 3,2 m/s, correr 5,2 y agachado 1,8 (`Data/Players/MovementSettings_Prototype.asset`).
- La cámara cuelga de `CameraPivot`, no de la cabeza del modelo. Cambiar el modelo no la mueve.

### 1.4 Animaciones

Todas en `CharacterAnimator.cs`, en `LateUpdate`, con cinemática inversa:

| Estado | ¿Existe? |
|---|---|
| Reposo, andar, correr, agachado, de lado y hacia atrás | Sí |
| Giro parado, inercia y jadeo tras correr | Sí |
| Linterna, objeto en la mano, usar, cambiar batería | Sí |
| Entrar en escondites, reanimar, derribado y arrastrarse | Sí |
| Dedos, gestos de la cara, parpadeo, cojera | No |

La cojera solo aparece en la cinemática final, con código propio (`World/Extraction/EscapeActor.cs`).

### 1.5 Manos y objetos

- **Primera persona:** el propietario ve dos brazos rígidos, sin huesos. El izquierdo es el derecho reflejado. Cuelgan de la cámara (`HandRig` y `LeftHand`).
- **Tercera persona:** la mano del cuerpo persigue un punto de agarre con cinemática inversa. La derecha lleva la linterna; la izquierda, el objeto elegido.
- `Inventory/Network/HeldItemVisuals.cs` enseña el objeto según el inventario replicado.
- `Inventory/Network/CarriedItemVisuals.cs` enseña el fusible, colgado de la cadera. La llave o tarjeta que se lleva se ve en la mano izquierda libre (`HeldItemVisuals`, 2026-12-31): en el pecho atravesaba la ropa.

### 1.6 Prototipo ya existente (carpeta HUMANOID)

Seis personajes (Elena, Valeria, Mateo, Damián, Tomás y Héctor: 2 mujeres y 4 hombres) sobre cuerpos de Quaternius, con ropa generada por código. Según sus informes 003 y 004:

- Avatares Humanoid válidos, 52 huesos reconocidos y 43 clips.
- Los clips **no** incluyen cojear, arrastrarse ni andar de lado o hacia atrás.
- Falta probar en Play los cambios entre animaciones.

Medido ahora: de 13.600 a 17.900 triángulos por personaje, contando todas sus mallas generadas. **No están en el juego y siguen sin commit.**

## 2. Arquitectura actual: visual y red

### 2.1 Piezas

```
Player (NetworkObject + NetworkTransform del propietario)
├─ CameraPivot                 cámara, y solo para el propietario:
│  └─ HandRig                  linterna, agarre, FirstPersonArm
│     └─ LeftHand              objeto, FirstPersonArm_Left
└─ Character                   lo que ven los demás
   ├─ Hips → … 17 huesos
   ├─ Tecnico   (Body, Accent)
   └─ Tecnica   (BodyFemale, AccentFemale)
```

Orden en cada fotograma (`LateUpdate`): objeto en mano (40) → objetos llevados (45) → `HandRig` (50) → cinemática final (95) → `CharacterAnimator` (100) → espectador (105).

### 2.2 Qué viaja por la red

| Dato | Quién lo escribe | Uso visual |
|---|---|---|
| Posición y giro (`NetworkTransform`) | **Propietario** | Pasos, inercia |
| Agachado e inclinación de la mirada | **Propietario** (`PlayerMotor.cs`) | Postura, cabeza, linterna |
| Aspecto: 1 byte (`PlayerAppearance.look`) | Host | Qué cuerpo se ve |
| Número de jugador y nombre (`PlayerIdentity`) | Host | Color |
| Linterna, inventario, vida, quién reanima | Host | Manos, derribo, reanimación |
| Gesto de usar | RPC a los demás | Alargar la mano |

**Sobre «la autoridad del host»:** el movimiento lo decide el propietario, y el host valida la velocidad y corrige (`Players/Network/ServerMovementGuard.cs`). Es la propuesta T-22, que sigue **pendiente de aprobación**. Este plan no la cambia.

Los huesos no se sincronizan. Cada equipo calcula la postura. No hay `NetworkAnimator`, y **no conviene añadirlo**: duplicaría datos que ya se envían.

### 2.3 Identidad de cada jugador

1. El menú guarda la elección en el equipo (`UI/Prototype/ConnectionMenu.cs:557`).
2. Al entrar, el propietario la pide al host, que la limita a 0–1 y la replica (`Players/Visuals/PlayerAppearance.cs:51`).
3. El color sale de la plaza 1–6: rojo, azul, verde, amarillo, morado y naranja (`Players/Network/PlayerIdentity.cs:15`). Se aplica a brazaletes, cresta del casco y placa de la espalda.
4. El nombre es «Jugador N».

Dos jugadores pueden llevar el mismo aspecto; solo los separa el color. El módulo `Roles` **está vacío**: no hay roles que enlazar todavía.

### 2.4 Dependencias entre el modelo y el resto

| Sistema | De qué depende | Si cambia el modelo |
|---|---|---|
| `CharacterAnimator` | 17 huesos en orden, sin giro en reposo | **Se rompe** con un FBX conectado directamente |
| `HandRig.KeepArmOpen` | Hombro, codo y mano derechos | Funciona si esos huesos siguen |
| `CarriedItemVisuals` | Hijo de la cadera | Hay que recolocar los objetos sobre la ropa nueva |
| `PlayerCameraRig` | Lista fija de mallas a ocultar | Una malla olvidada **tapa la cámara** del propietario |
| `PlayerIdentity` | Lista fija de mallas a colorear | Colorea la malla **entera**: hace falta una aparte |
| `PlayerHiding.cs:46` | Todas las mallas del jugador al esconderse | Una malla creada después quedaría visible |
| `IntroCamera.cs:154` | Un hijo llamado `Character` | Hay que conservar ese nombre |
| `EscapeActor.cs:50` | `Character` y los huesos **por nombre** | **Se rompe** sin adaptación (R2) |
| `CaptureTrail.cs` | Un objeto llamado `Torch` | No usar ese nombre en los modelos |

**No dependen del modelo:** colisión del jugador, detección de objetos, visión de las criaturas (usa los ojos y la postura, no la malla), dardos (cápsula calculada en `World/Interaction/Darts.cs`) y validación de movimiento.

## 3. Problemas y riesgos

| # | Riesgo | Gravedad | Respuesta |
|---|---|---|---|
| R1 | **Giro de los huesos.** `SetRestPose` y `Rotate` ponen `rotation = transform.rotation × ángulo` (`CharacterAnimator.cs:77` y `:444`). En Blender cada hueso apunta a lo largo de su eje Y | Alta | Esqueleto lógico + adaptador (§4) |
| R2 | **Cinemática final.** `EscapeActor` copia `Character`, destruye **todos** sus scripts (`EscapeActor.cs:56`) y busca huesos por nombre. El adaptador desaparecería y los cuerpos quedarían congelados | Alta | Permitir ahí el adaptador; nombres distintos para los huesos reales |
| R3 | **El prefab se regenera desde cero** en tres menús: «Regenerar assets», «Regenerar modelos de objetos» y «Reparar mallas y prefabs». Lo conectado a mano **se perdería** | Alta | Conectar los modelos desde `BuildPlayerPrefab` |
| R4 | «Regenerar solo los personajes» exige exactamente 4 mallas con nombres fijos | Media | Retirarlo al final |
| R5 | Pruebas atadas al modelo actual: 4 mallas, nombres `Tecnico`/`Tecnica`, y ningún triángulo de más de 6 cm (`HeldItemTests.cs:41`). Un modelo ligero correcto **fallaría** | Media | Reescribirlas por intención, no borrarlas |
| R6 | Preferencia guardada, menú y host solo admiten 2 aspectos | Media | Ampliar los tres a la vez |
| R7 | **Versiones mezcladas.** No se ha encontrado una versión de protocolo propia: un equipo antiguo podría recibir un aspecto que no conoce | Media | Aspecto desconocido → Técnico; jugar todos con la misma versión |
| R8 | Ropa clara (Médico, Comunicador): la linterna ya aclara mucho el traje ocre en las capturas | Media | Limitar la claridad (§5.4) y probar a oscuras |
| R9 | Cabello largo y auriculares: atraviesan hombros y cuello al agacharse o arrastrarse | Media | El de la Médico debe verse **largo**: pesos a cabeza, cuello y pecho, un hueso extra si hace falta; sin física de tela |
| R10 | Caras visibles y quietas: de cerca pueden parecer maniquíes | Media | Desde el 2026-12-23 parpadean y miran (§14). Expresión neutra creíble y buena mirada; revisar a 1 m con la linterna |
| R11 | El trabajo del encargo 012 (HUMANOID) debe conservarse íntegro y **sigue sin commit**: hoy no tiene respaldo | **Alta** | No tocar esa carpeta. Guardarlo en un commit local cuando el usuario lo autorice |
| R12 | No hay medida de rendimiento con seis jugadores | Media | Medir antes y después (§7.4) |
| R14 | Las referencias son de una sola vista y varias no coinciden con la descripción escrita (§5.5) | Media | Resolver cada diferencia con el usuario antes de modelar ese personaje |
| R15 | El ajuste gráfico «Bajo» no aligera los personajes: `GraphicsPreferences.cs` cambia resolución, sombras, bordes y efectos, pero no los LOD ni las texturas | Media | LOD y texturas según calidad (§7.3) |
| R13 | Dos procesos a la vez: la parte 5 del encargo 013 (rendimiento) está en curso en IDEAS | Baja | Integrarla antes de tocar el prefab |

## 4. Arquitectura

### 4.1 Opciones

| | A. Adaptador sobre el animador actual | B. Reescribir el animador | C. `Animator` Humanoid con clips |
|---|---|---|---|
| Qué es | El esqueleto actual calcula; otro componente copia la postura al de Blender | `CharacterAnimator` aprende a tratar huesos girados | Clips y mezcla de estados |
| Riesgo | Bajo | Medio: toca lo que ya funciona | Alto |
| Estados cubiertos | Todos los de hoy | Todos los de hoy | Faltan clips de arrastre, laterales, reanimar y escondites |
| Pies y manos | Como hoy | Como hoy | Hay que rehacer los ajustes |
| Calidad de movimiento | La actual | La actual | Potencialmente mejor |

**Elegida: A.** Es la única que cumple la condición del usuario de no eliminar ni reemplazar el controlador actual y de mantener las animaciones. B queda descartada. C no se hará en este trabajo, pero los huesos se nombran y ordenan para no cerrarla.

### 4.2 Decisiones técnicas definitivas: esqueletos de Blender y animador actual

«Definitivas» quiere decir que es lo que se implementará si el usuario lo aprueba. **La etapa 1 las ha probado con un maniquí (§13).** Confirmadas todas salvo dos cambios: T14 y T17, en la tabla.

```
Datos replicados → CharacterAnimator → 17 huesos lógicos → Adaptador → esqueleto de Blender → malla
   (sin cambios)      (sin cambios)       (sin cambios)       (nuevo)       (nuevo)
```

| # | Decisión | Por qué |
|---|---|---|
| T1 | `PlayerMotor`, `ServerMovementGuard`, `PlayerInteractor`, `CharacterAnimator` y `HandRig` **no se modifican** | Condición del usuario |
| T2 | Los 17 huesos actuales se quedan como **esqueleto lógico**, sin malla | Objetos llevados, brazos y cinemática ya dependen de ellos |
| T3 | Un componente nuevo, `SkeletonAdapter`, copia la postura. **Solo lee** el esqueleto lógico y **solo escribe** en el de Blender | Si falla, se estropea el dibujo, no el juego |
| T4 | Por hueso: `giro real = giro lógico × diferencia`, con `diferencia = inverso(giro de la raíz) × giro real en reposo` | En reposo los huesos lógicos tienen el giro de la raíz. Así da igual hacia dónde apunte cada hueso en Blender |
| T5 | **Posición: solo la cadera.** Los demás conservan la longitud del FBX | Es lo que hace el animador: solo fija la posición de la cadera (`CharacterAnimator.cs:211`, `:241` y `:285`) |
| T6 | Las medidas de cada cuerpo se leen del FBX y se pasan a `SetRestPose`, que ya existe (`:77`) | Pies y manos llegan bien con distintas estaturas |
| T7 | **Pose de reposo: brazos bajados unos 48°, como la actual**, no en T | Es la que el código usa hoy y deforma mejor el hombro, porque casi siempre van bajados |
| T8 | Al medir, cada brazo y pierna real se alinea antes con la dirección del lógico | Corrige pequeñas diferencias y permite probar con el maniquí del prototipo, que tiene otra pose |
| T9 | Las diferencias se calculan **al construir el prefab** y se guardan en él | Nada que calcular en partida; un error se ve antes de jugar |
| T10 | Orden de ejecución **110**: después de la cinemática final (95), el animador (100) y el espectador (105) | Siempre copia la postura ya terminada del fotograma |
| T11 | Un adaptador en cada `Look_…`, con todas sus referencias dentro de `Character` | Solo trabaja el aspecto activo, y al copiar `Character` la copia apunta a sus propios huesos |
| T12 | `EscapeActor` conserva **solo** ese componente al limpiar la copia (`EscapeActor.cs:56`) y copia solo el aspecto activo | Sin esto los cuerpos quedan congelados en la cinemática final |
| T13 | Huesos reales con prefijo `SW_` | `EscapeActor` busca por nombre y no debe confundirlos con los lógicos |
| T14 | Clavículas y puntas de los pies: quietas respecto a su hueso padre. Dedos: dos poses, relajada y agarre. Se cierran solo si la mano del juego está de verdad en el objeto, y nunca al esconderse | Al reanimar o esconderse, el juego aparta la mano y deja la linterna en su soporte: sin esto el brazo la perseguía (hasta 97 cm) |
| T15 | FBX importado como **Generic**, sin `Animator` | El adaptador no usa Avatar |
| T16 | Sin `NetworkAnimator`, sin variables ni componentes de red nuevos | El aspecto sigue siendo el byte que ya se replica |
| T17 | **Agarre humano (nuevo).** Mientras sujeta algo, el adaptador recoloca la mano y el codo del modelo: palma hacia dentro y arriba, objeto en diagonal. El antebrazo asume la mitad del giro de la muñeca | El juego orienta un puño redondo: pide la muñeca girada 154° y doblada 81°. Un guante sin dedos lo disimula; una mano, no |

**Cambios respecto a la primera versión de este plan:** antes se proponía pose T e importación Humanoid. Al leer la cinemática inversa se vio que la pose actual es con los brazos bajados (`CharacterFactory.cs`, `MaleRest`) y que el adaptador no necesita Humanoid. Los nombres y la jerarquía siguen siendo compatibles por si algún día se usan clips.

**Qué puede obligar a parar en la etapa 1:**

| Comprobación | Límite propuesto |
|---|---|
| Distancia entre cada articulación lógica y la real, en todas las posturas de §1.4 | Menos de 1 cm |
| Pies al andar, correr y agacharse | Sin hundirse ni patinar más que hoy |
| Muñeca al agarrar la linterna | Sin estrangularse; si ocurre, un hueso de torsión por antebrazo |
| Copias de la cinemática final | Se mueven |
| Archivos de T1 | Sin ningún cambio |

Si alguna falla sin arreglo dentro del adaptador, **se para y se consulta**. No se modificará el animador para salvarlo.

### 4.3 Jerarquía

```
Character                      mismo nombre que hoy
├─ Hips → … 17 huesos          lógicos, sin malla
├─ Look_Tecnico                activo solo el elegido
│  ├─ SW_Root → SW_Hips → …    huesos reales, con prefijo SW_
│  ├─ Body_LOD0 / 1 / 2
│  └─ Accent_LOD0 / 1 / 2      color del jugador
├─ Look_Medico … Look_Logistica
```

- **Los seis dentro del prefab, inactivos menos uno.** Es lo que se hace hoy con dos. Así las listas de ocultar y colorear siguen siendo fijas, y escondites e introducción funcionan sin cambios. Coste: las texturas de los seis quedan en memoria (§7.2).
- `EscapeActor` debería copiar solo el aspecto activo.
- **Por decidir en la etapa 3: el módulo.** El agarre lee `HandRig` y `PlayerHiding`, que están en `Players`, pero `EscapeActor`, que debe conservar el adaptador, está en `World` y no puede depender de `Players`. Propuesta: adaptador en `Players` y una interfaz mínima en `World` para reconocerlo.

### 4.4 Partes del personaje

Modular en Blender, unido al exportar. El manual de Unity recomienda un solo `SkinnedMeshRenderer` por personaje y pocos materiales.

| Parte | En Blender | En Unity |
|---|---|---|
| Cabeza, cuerpo, ropa, botas, guantes | Objetos separados | Unidos en `Body` |
| Cabello | Objeto separado | En `Body`, con material propio si usa transparencia |
| Accesorios rígidos | Separados | En `Body`, con peso 100 % a un hueso |
| Rostro | Propio de cada personaje | En `Body`; sin formas faciales al principio |
| Bandas de color | Separadas | `Accent`, malla aparte |
| Brazos en primera persona | Archivo propio | Mallas fijas, como hoy |

Se borra la piel que queda bajo la ropa.

### 4.5 Primera persona

- Cada aspecto aporta su brazo derecho, con la manga y el guante que le tocan. El izquierdo sigue siendo el reflejo.
- **Contrato:** origen en el eje del mango de la linterna, +Z hacia delante, muñeca cerca de (0,030; −0,052; −0,085) m, sin huesos ni colisión y sin proyectar sombra.
- El propietario sigue sin ver su cuerpo ni su sombra: es intencionado, porque taparía su propia linterna.

### 4.6 Identidad y red

- El mismo byte pasa de 2 a 6 valores. **Ni variables de red ni componentes de red nuevos.**
- Orden propuesto: 0 Técnico, 1 Médico, 2 Investigador, 3 Explorador, 4 Comunicador, 5 Logística. Quien tenga guardada «La técnica» (1) pasaría a la médica.
- El host sigue validando el valor. **Los aspectos se pueden repetir.**
- **El personaje es solo estético (decidido).** No cambia vida, velocidad, ruido, inventario, colisión, altura de los ojos ni interacción. El aspecto no se consulta en ningún sistema de juego, y una prueba lo vigila (§9.1).
- Se distingue a cada jugador por **rostro y silueta** y por el **color de su plaza**.

**Color de jugador (decidido: se conserva, discreto).** Forma concreta **[propuesta]**:
- Banda estrecha en los dos brazos y una marca pequeña en la espalda: visible desde cualquier lado y como mucho un 3 % de la superficie del cuerpo.
- Va en `Accent`, con una textura de tela gastada que apaga el color. `PlayerIdentity` y sus seis colores no cambian.
- Borde oscuro, para que la banda amarilla no se pierda en el overol amarillo del Técnico.
- El uniforme nunca se tiñe. Sin brillo propio: no debe delatar al jugador a oscuras.

## 5. Exportación Blender → FBX → Unity

Comprobado: está instalado Blender **5.3.1**, que solo trae el exportador FBX clásico (`export_scene.fbx`). Valores **validados en la etapa 1** con el maniquí: raíz sin giro, escala 1, 40 huesos y tobillo a 0,100 m.

### 5.1 Archivos

| Qué | Dónde |
|---|---|
| Fuente `.blend` | `ArtSource/Characters/<Nombre>/` (fuera de `Assets`; así Unity no lo importa) |
| Modelo | `Assets/_Project/Art/Characters/<Nombre>/CH_<Nombre>.fbx` |
| Brazo | `CH_<Nombre>_FP.fbx` |
| Texturas | `T_<Nombre>_<Zona>_{BaseColor,Normal,Mask}.png` |
| Clips, si los hay | `Assets/_Project/Art/Characters/Shared/` |

`.fbx`, `.blend` y `.png` ya van por Git LFS (`.gitattributes`).

### 5.2 En Blender

- Unidades métricas, escala 1. Pies en el origen, mirando a −Y.
- Ubicación, giro y escala aplicados en malla y esqueleto.
- **Brazos bajados unos 48°**, con las mismas direcciones que la pose actual, y pulgares hacia delante (T7). La orientación del pulgar importa: el agarre de la linterna la da por supuesta (`CharacterAnimator.cs:334`).
- **Tobillo a unos 0,10 m del suelo**, porque el animador usa esa altura fija.
- **Brazos: unos 52 cm de hombro a muñeca** (28 + 25) y hombro a 1,43 m de alto, casi en el plano del cuerpo (z −0,01), como el modelo actual. Más cortos o con el hombro retrasado, cinco objetos quedan fuera de la mano (§13.3). En la Médica y la Comunicadora, comprobarlo con su escala.
- Altura total de **1,80 m como máximo**, con pelo y accesorios. Espalda y equipo dentro de un radio de 0,35 m.
- Máximo 4 huesos por vértice, pesos normalizados.

| Opción del exportador | Valor |
|---|---|
| Objetos | Solo selección: `Armature` y `Mesh` |
| Apply Scalings | `FBX All` |
| Forward / Up | `-Z Forward` / `Y Up`, **girando 180° todo al exportar** (lo hace el script): si no, con «Bake Axis Conversion» el modelo llega de espaldas |
| Apply Transform | Desactivado |
| Smoothing | `Face` |
| Triangulate Faces | Activado |
| Only Deform Bones | Activado |
| **Add Leaf Bones** | **Desactivado** (viene activado) |
| Primary / Secondary Bone Axis | `Y` / `X`, **iguales en los seis** |
| Baked Animation | Desactivado en modelos (viene activado) |
| Embed Textures | Desactivado |

Conviene un script de exportación único, para que los seis salgan idénticos.

### 5.3 En Unity

| Pestaña | Ajuste |
|---|---|
| Model | Scale Factor 1; Convert Units sí; **Bake Axis Conversion sí** (así se importó el prototipo) |
| Model | Sin cámaras, luces, colisión ni Blend Shapes |
| Model | Normales importadas; tangentes calculadas (Mikktspace) |
| Model | Read/Write desactivado. Hoy hay pruebas que leen la malla: comprobar si lo exigen |
| Rig | **Generic**, 4 huesos por vértice, «Strip Bones» desactivado |
| Rig | **Optimize Game Objects desactivado**: el adaptador necesita los huesos |
| Animation | Desactivado en los modelos |
| Materials | Materiales del proyecto, no los del FBX |

**Aceptación:** raíz sin giro y con escala 1, los 40 huesos con su nombre y jerarquía, altura correcta y consola limpia.

### 5.4 Dirección artística

**El nivel es la referencia visual principal (decidido).** Los personajes deben parecer del mismo mundo que los escenarios, no de otra franquicia: hormigón manchado, metal pintado y gastado, óxido, luz roja de emergencia, verde de monitores y mucha oscuridad.

- Telas mates y usadas. Suciedad en rodillas, bajos y puños.
- «Blanco» y «azul claro» se resuelven como **gris hueso** y **azul grisáceo**. Claridad orientativa del color base: hasta un 55–60 %. Validar con la linterna.
- El amarillo del Técnico enlaza con el traje ocre actual.
- La silueta debe reconocerse a 8 m y a oscuras. El color no basta.
- Figuras de trabajo creíbles, sin sexualizar. Sin logotipos ni diseños de otros juegos.

- **No se sustituye ningún uniforme por ropa militar, de supervivencia o civil.** El chaleco y las protecciones del Explorador son equipo de trabajo del laboratorio, no tácticos.
- Prueba de pertenencia: cada personaje se revisa **dentro de una sala del nivel**, con su luz, junto a una puerta y un monitor. Nunca solo sobre fondo neutro.

### 5.5 Identidad y referencias

| Personaje | Sexo | Uniforme decidido |
|---|---|---|
| Técnico | Hombre | Overol amarillo y gris, herramientas, botas |
| Médico | Mujer | Uniforme azul claro, cabello largo, proporciones femeninas definidas pero naturales |
| Investigador | Hombre | Chaqueta científica, dispositivos de análisis |
| Explorador | Hombre | Overol gris, chaleco funcional, protecciones |
| Comunicador | Mujer | Uniforme blanco y gris, auriculares y radio |
| Logística | Hombre | Uniforme gris azulado, accesorios de suministros |

**Rostros visibles (decidido).** Los seis difieren en rostro, edad aparente, peinado **y** complexión; no vale la misma cabeza con otro pelo. Se revisan juntos en una lámina, también sin color, antes de texturizar. Edad, rasgos y peinado concretos salen de las referencias o los aprueba el usuario: aquí no se inventan.

**Las complexiones no cambian el juego:** misma cápsula de colisión (0,35 m de radio y 1,80 m de alto) y mismos ojos a 1,65 m. Por eso la espalda y el equipo deben caber en ese radio.

**Referencias recibidas (usuario, 2026-12-22).** Una imagen por personaje, en `ArtSource/Characters/<Nombre>/Referencias/`. Todas son de una sola vista: **falta ver espalda y laterales**.

| Personaje | Qué muestra la imagen | Diferencia con lo escrito o dato que falta |
|---|---|---|
| Técnico | Traje amarillo con ribetes naranjas, gorra con orejeras, cinturón con aparatos, bolsas negras en los muslos, rodilleras, guantes y botas grises | **No tiene cara** (es un maniquí). El segundo color es naranja y negro; el texto dice gris |
| Médico | Bata blanca abierta sobre uniforme azul claro, cabello castaño recogido, zapatillas blancas | El texto dice solo uniforme azul claro, cabello largo y botiquín; la bata larga tapa las piernas y habría que deformarla al agacharse |
| Investigador | Bata blanca cerrada, camisa de cuadros amarillos, corbata, gafas, pantalón y zapatos oscuros | No lleva dispositivos de análisis. Misma dificultad con la bata |
| Explorador | Guardia de seguridad: camisa gris, chaleco con «SECURITY», pantalón azul, funda en la pierna | **Contradice** el overol gris con equipo de exploración y la norma de no usar ropa militar |
| Comunicador | Traje blanco y turquesa manchado, cuello alto, auriculares, gafas, visor en la frente, radio a la espalda | Turquesa en vez de gris. No se ven los pies. La radio y su antena salen de la cápsula del juego |
| Logística | Overol azul vaquero arremangado, riñonera y cinturón naranjas, gafas protectoras, rodilleras, botas negras | El texto pide gris azulado y credencial, que no aparece |

**Procedencia.** Según los enlaces que las acompañaban, varias son de otros juegos o de otros autores (Star Citizen, The First Descendant, The Expanse, War Commander, DeviantArt, Meshy). Sirven para tomar prendas, colores y siluetas; **no se copian** el diseño exacto, los logotipos (AIM, SECURITY, insignias) ni las caras. Cada personaje tendrá rostro e insignias propios. No incluirlas en la versión publicada del juego.

## 6. Esqueleto y animaciones

### 6.1 Esqueleto común

Unity recomienda usar los menos posibles. Este reparto incluye los 15 que exigiría Humanoid si algún día se usan clips.

| Grupo | Huesos |
|---|---:|
| Raíz | 1 |
| Los 17 actuales | 17 |
| Clavículas | 2 |
| Puntas de los pies | 2 |
| Dedos: pulgar, índice y un grupo para los otros tres, con 3 huesos cada uno | 18 |
| **Total** | **40** |

- Mismos nombres, jerarquía y orientación en los seis. Cambian las longitudes, según la complexión de cada uno.
- Nombres con prefijo: `SW_LeftUpperArm`. Sin él, `EscapeActor` podría confundir los reales con los lógicos.
- Huesos de torsión de antebrazo: solo si la muñeca se deforma mal al agarrar la linterna.
- Un hueso extra de cabello, solo para la médica y si hace falta.

### 6.2 Animaciones

| Capa | Fuente | Cuándo |
|---|---|---|
| Cuerpo completo | `CharacterAnimator` actual | Desde el principio |
| Dedos | Dos poses en el adaptador | Desde el principio |
| Postura propia de cada personaje | Pequeños ajustes | Después |
| Clips Humanoid compartidos | Blender o biblioteca con licencia revisada | Fuera de este trabajo: se mantienen las animaciones actuales |

Si se usan clips: sin desplazamiento propio (`applyRootMotion` desactivado), porque quien mueve es `PlayerMotor`; y elegidos en cada equipo según los datos replicados.

Los clips del prototipo son CC0 según los archivos incluidos en el paquete, pero su informe avisa de que la web general del autor muestra otra licencia. **Revisar antes de publicar.**

## 7. Presupuesto de rendimiento

### 7.0 Equipos

| Equipo | Para qué | Estado |
|---|---|---|
| Portátil del usuario: RTX 5050 Laptop, 75 W | Referencia de calidad Alta | Dato del usuario; **sin medir** |
| PC donde se trabaja ahora: RTX 3060, 12 GB, i5-10400F | Comparar antes y después | **Medido (§13.4).** Más holgado que un equipo modesto: no sirve para aprobar el mínimo |
| Equipo modesto | Que el juego «funcione bien» | Decidido como meta; **falta un modelo concreto** |

Meta provisional **[propuesta]**, con seis jugadores visibles a 1080p: 60 FPS en Alta en el portátil; 60 en Media con 4 GB de memoria gráfica; 30 en Baja con 2 GB. Son los cortes de memoria que ya usa el juego para elegir calidad (`GraphicsPreferences.cs:78`).

### 7.1 Por personaje

**25.000 triángulos es un objetivo inicial, no un límite (decidido).** Las cifras se ajustan con la medida de seis jugadores: si sobra margen, el detalle extra va primero a la cara; si falta, se recorta antes en LOD1 y LOD2.

| Concepto | Hoy | Objetivo inicial | Aviso: justificar si se supera |
|---|---:|---:|---:|
| Triángulos LOD0 | ~162.000 | 25.000 | 35.000 |
| Triángulos LOD1 | — | 12.000 | 15.000 |
| Triángulos LOD2 | — | 4.000 | 6.000 |
| Materiales, con el de color | 11–12 | 3 | 4 |
| Mallas con huesos activas | 2 | 2 | 2 |
| Huesos | 17 | 40 | 45 |
| Brazo en primera persona | 15.232 | 5.000 | 8.000 |

El encargo 012 permitía 45.000 triángulos y 6 materiales. Aquí se propone menos, porque puede haber seis jugadores.

**Cuenta para cinco compañeros visibles, por pasada y sin LOD:** hoy unos 808.000 triángulos; con el objetivo, 125.000. Cada luz con sombra que los alcance añade otra pasada.

### 7.2 Texturas

| Zona | Tamaño | Mapas |
|---|---|---|
| Ropa y equipo | 2048 | Color, normal, máscara |
| Cabeza, manos y cabello | 1024 | Color, normal, máscara |

Con compresión BC7 y mipmaps: unos 20 MB por personaje y **120 MB los seis** (cálculo, no medida). La máscara sigue el formato URP/Lit que ya usa el proyecto. En calidad baja bastaría con 1024 para la ropa.

### 7.3 LOD y sombras

- `LODGroup` con mallas hechas a mano o reducidas en Blender y revisadas. **No el Mesh LOD automático:** según el manual, en mallas con huesos deforma siempre el LOD0 y no tiene en cuenta los pesos.
- Cambios orientativos: LOD1 hacia 8 m y LOD2 hacia 18 m. Ajustar con la linterna, que alcanza 24 m, y con la calidad: `lodBias` es 2 en PC y 1 en Mobile.
- Los niveles Bajo, Medio y Alto del menú **no cambian hoy los LOD ni las texturas**. Propuesta para la etapa 6: que Bajo adelante los LOD y use texturas de personaje a la mitad.
- `Accent` se conserva también en LOD2, dentro del límite de triángulos: identifica al jugador.
- Sombras: activas en `Body`; desactivadas en `Accent`, cabello fino y brazos en primera persona.
- «Update When Offscreen» desactivado en partida. La cinemática final lo activa en sus copias.
- **GPU Resident Drawer:** apagado desde el 2026-12-27 (medido: ver [`RENDIMIENTO.md`](RENDIMIENTO.md)). Cuando estaba activo en PC excluía objetos con `MaterialPropertyBlock` y pedía `MeshRenderer`. No contar con él para los personajes.

### 7.4 Punto de partida y criaturas

- Última medida guardada en esta copia (14-12-2026, RTX 3060, i5-10400F, 1920×1080, dentro del editor): entre 106 y 119 FPS con energía. **Es un solo jugador y sin criaturas**, y es anterior a las alas nuevas.
- Con seis jugadores visibles ya hay medida de los modelos actuales: §13.4.
- Las criaturas pesan más: Rastreador 115.000 triángulos, Observador 309.000, Trepador 315.000, Residente 337.000, Cabrío 404.000 y Huésped **686.000**. En Pesadilla salen las seis: unos 2,17 millones. Aligerar a los jugadores ayuda, pero **no resuelve ese coste**. Queda fuera de este trabajo.

### 7.5 Validación con seis jugadores visibles

1. Escena de prueba aparte, con los seis en cuadro a 2–6 m, en la sala más cargada, todos con linterna y sombras.
2. Tres variantes: modelos actuales, seis nuevos y seis nuevos sin sombras (para saber qué parte cuestan).
3. Mismo recorrido de cámara. Anotar FPS medios, el peor 1 %, tiempo de CPU y GPU, y memoria de texturas.
4. Repetir con el juego compilado, no solo en el editor, **en el portátil** y en un equipo modesto.
5. Después, partida real con seis jugadores y criaturas (§9.2).

La primera medida se hace con los modelos **actuales**, en la etapa 0. Hasta tener un personaje nuevo, seis copias del maniquí solo dan una idea, no un resultado.

## 8. Plan por etapas **[propuesta]**

Cada etapa termina con una parada para que el usuario apruebe.

| Etapa | Qué se hace | Se da por buena si |
|---|---|---|
| **0. Preparación** | Recibir las referencias (§5.5); respaldar HUMANOID; ADR del adaptador; medir seis jugadores con los modelos actuales | Referencias en su carpeta, respaldo hecho y medida guardada |
| **1. Prueba técnica** — hecha, §13 | Adaptador en una escena aparte, con el cuerpo CC0 del prototipo como maniquí. Sin tocar `Player.prefab` | Se cumplen los límites de §4.2 |
| **2. Primer personaje** | Técnico en Blender, según su referencia: silueta → rostro → modelo → pesos → texturas → LOD → brazo | El usuario lo aprueba con luz del laboratorio |
| **3. Integración del Técnico** | `BuildPlayerPrefab`, `EscapeActor`, colores, brazos y pruebas. El resto sigue con el modelo actual | Pruebas de §9 con dos equipos y primera medida con seis copias del Técnico |
| **4. Médica** | El segundo cuerpo: otra altura y cabello largo | Lo mismo, y sin cabello atravesado |
| **5. Los otros cuatro** | Investigador, Explorador, Comunicadora, Logística, de uno en uno; menú con seis | Se reconocen los seis a 8 m y a oscuras |
| **6. Rendimiento** | Ajuste de LOD, sombras y texturas | Igual o mejor que la medida de la etapa 0 |
| **7. Cierre** | Los dos cuerpos generados dejan de usarse. **Nada se borra** sin autorización expresa; lo del encargo 012 se conserva siempre | El usuario lo autoriza |

**Vuelta atrás:** hasta la etapa 7 se conservan los cuerpos actuales. Un aspecto que falle vuelve a ellos sin tocar la red.

**Archivos que cambiarían en la etapa 3, solo con aprobación:**
- `PlayerAppearance.cs`: seis aspectos y brazos.
- `ConnectionMenu.cs`: selector.
- `EscapeActor.cs`: conservar el adaptador y copiar solo el aspecto activo.
- `PrototypeAssetBuilder.cs`: montar los modelos en el prefab.
- Pruebas de §9.1, y el adaptador nuevo.

`PlayerMotor`, `ServerMovementGuard`, `PlayerInteractor`, `CharacterAnimator` y `HandRig` **no cambian** (T1). Si la etapa 1 demuestra que no basta, se para y se consulta.

## 9. Pruebas

### 9.1 Automáticas

| Prueba | Acción |
|---|---|
| `PrefabMeshTests` | Conservar: detecta cuerpos sin malla, huesos o materiales |
| `ArchitectureTests`, `PackageVersionTests` | Conservar: ni dependencias cruzadas ni paquetes cambiados |
| `PlayerAppearanceTests`, `HeldItemTests` | Adaptar a seis aspectos y a mallas ligeras |
| `PlaytestFixesTests`, `LabCaptureTests` | Adaptar si cambian los brazos o los nombres |
| `HostSession`, `Hiding`, `Vitals`, `Escape`, `Intro`, `FlashlightVisual` | Pasar sin cambios de comportamiento |

**Nuevas:**
- Los seis FBX tienen los mismos huesos, con igual nombre y jerarquía.
- Los seis aspectos dan los mismos valores de juego: cápsula, velocidades, ojos, vida e inventario.
- Ningún modelo trae colisión, cámara, luz ni `NetworkObject`.
- Cada personaje cumple materiales, huesos y altura. Los triángulos avisan, no bloquean.
- Con cada aspecto, **todas** sus mallas están en la lista de ocultar al propietario.
- El color se aplica a `Accent` y no a `Body`.
- El adaptador coincide con el esqueleto lógico en cada postura.
- Un aspecto fuera de rango se convierte en Técnico.
- Las copias de la cinemática final se mueven.
- Regenerar el prefab conserva los seis modelos.

### 9.2 Multijugador, con procesos reales

Las pruebas automáticas usan un solo proceso. Esto pide Multiplayer Play Mode (hasta 4) o el juego compilado (5–6), y al menos una sesión entre dos equipos.

- [ ] El host ve el aspecto y el color del cliente, y al revés.
- [ ] Con 6 jugadores: cada uno se ve igual en todos los equipos. Repetir con aspectos repetidos.
- [ ] El último en entrar ve bien a los anteriores.
- [ ] Nadie ve su propio cuerpo, cabello ni accesorios: quieto, corriendo, agachado y mirando arriba y abajo.
- [ ] Andar, correr, agacharse, ir de lado y hacia atrás: los pies no patinan ni se hunden.
- [ ] La linterna ajena sale de la mano y apunta donde mira.
- [ ] Cada objeto se ve en la mano, y se guarda y se suelta bien. Fusible y llave no flotan.
- [ ] Coger objetos y abrir puertas funciona igual con un compañero delante.
- [ ] Conductos, puertas y rincones: ni atascos ni correcciones nuevas de `ServerMovementGuard`.
- [ ] Todos los escondites: el cuerpo entero desaparece y vuelve.
- [ ] Derribo, arrastre, reanimación, muerte y espectador.
- [ ] Un dardo acierta igual que antes a un jugador.
- [ ] Introducción y cinemática final con 1, 2 y 6 jugadores.
- [ ] Todo lo anterior con 80 ms por sentido (`Tools/net/udp_delay.py`).
- [ ] Un cliente se va y otra partida empieza sin restos.
- [ ] El tráfico de red no aumenta (Multiplayer Tools).
- [ ] FPS con 6 jugadores + 2 criaturas, y con las 6 de Pesadilla, en calidad Alta y Baja.

La reconexión de 60 s (T-21) se prueba en `TEST_PLAN.md` §2i.

## 10. Decisiones del usuario (2026-12-22, D-25)

| Tema | Decidido |
|---|---|
| Lista | Los seis nuevos sustituyen al elenco anterior como selección principal |
| Encargo 012 | Archivos y modelos se conservan **íntegros** como respaldo y referencia: ni borrar ni sobrescribir |
| Rol | Personajes estéticos por ahora: sin efecto en habilidades, estadísticas ni mecánicas |
| Rostros | Visibles; desde el 2026-12-23, con parpadeo, mirada y cejas (§14); seis identidades distintas. La Médico conserva el diseño femenino seleccionado |
| Color de jugador | Se conserva, sin alterar mucho el uniforme ni romper la estética |
| Producción | Blender para modelar, FBX para integrar |
| Rendimiento | Debe ir bien en equipos modestos; 25.000 triángulos es objetivo inicial; validar con seis jugadores visibles |
| Estética | Manda el nivel; se respeta el vestuario seleccionado |
| Técnica | Multijugador, autoridad de movimiento, animaciones, interacción y controlador, intactos |

**Segunda respuesta (2026-12-22):** etapa 1 autorizada en escena independiente; respaldo del 012 en un commit local, sin subirlo; 60 FPS a 1080p con seis jugadores como objetivo inicial, sin dar por validado el mínimo hasta medirlo. Los diseños de los seis **ya están seleccionados**: no se rediseñan ni se inventa vestuario; antes de modelar se reúnen las referencias en `ArtSource/Characters/<Nombre>/Referencias/`.

**Falta del usuario:**

1. **Aprobar o corregir** los resultados de la etapa 1 (§13).
2. **Las diferencias entre imagen y descripción** (§5.5). Las del Técnico bloquean la etapa 2; el resto, la de cada personaje.
3. Medir en el portátil (§13.4) y, si se puede, en un equipo modesto.
4. Quién hace el modelado en Blender.

## 11. Lo que no se ha comprobado

- Rendimiento en el portátil y en un equipo modesto; en la sala más cargada, con criaturas o en calidad baja; y memoria de texturas (el maniquí casi no lleva).
- Partida entre dos equipos distintos: la prueba usó varios procesos en el mismo PC.
- Espectador, introducción y muerte definitiva con el maniquí.
- Abrir puertas, recoger y soltar: se probó el gesto de usar, no cada acción.
- Ropa, cabello largo y equipo: el maniquí no lleva. Los pliegues de cadera y rodilla hay que juzgarlos con el primer personaje real.
- Brazo en primera persona nuevo.
- Las referencias muestran una sola vista: espalda y laterales no se conocen.

## 12. Fuentes externas

- Unity: [modelos para animación](https://docs.unity3d.com/Manual/UsingHumanoidChars.html), [configurar el Avatar](https://docs.unity3d.com/Manual/ConfiguringtheAvatar.html), [modelos y rendimiento](https://docs.unity3d.com/Manual/ModelingOptimizedCharacters.html), [GPU Resident Drawer](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/make-object-compatible-gpu-rendering.html). Para Mesh LOD se usó el manual 6000.6 instalado con el editor (`lod/mesh-lod-introduction.html`).
- Blender: [exportador FBX](https://docs.blender.org/manual/en/latest/files/import_export/fbx_legacy.html), [opciones en la API](https://docs.blender.org/api/main/bpy.ops.export_scene.html). Los valores por defecto se leyeron en la instalación local 5.3.1.

## 13. Resultados de la etapa 1 (2026-12-22)

**Conclusión: el método funciona.** El esqueleto de Blender sigue la postura del juego sin tocar jugador, controlador, animador, interacción ni red. Hizo falta una pieza no prevista, el agarre humano (T17).

### 13.1 Qué se probó

- Escena aparte: `Assets/_Project/Prototypes/SkeletonBridge/Prueba_Esqueletos.unity`, copia de la de mecánicas. No está en la lista de escenas del juego.
- Código aparte: `Assets/_Project/Code/PrototypeSkeleton/`. Solo compila en el editor o con el símbolo `SKELETON_PROTOTYPE`: **no entra en el juego normal**.
- Maniquí CC0 del prototipo (Quaternius), convertido por `ArtSource/Prototypes/Esqueletos/convertir_maniqui.py`: hombre, mujer, hombre exportado en pose T y hombre de 25.000 triángulos con tres LOD. No es ninguno de los seis personajes.
- El jugador real se «viste» con el maniquí durante la partida. `Player.prefab` no se modifica.

![Maniquíes y modelo actual en las mismas posturas](images/prueba_esqueletos_etapa1.jpg)

### 13.2 Posturas, articulaciones y proporciones

Hombre, mujer y pose T, medidos fotograma a fotograma junto al modelo actual.

| Comprobación | Resultado |
|---|---|
| Tronco, cabeza y piernas: distancia al esqueleto del juego | **0,00 cm** en todas las posturas (límite: 1 cm) |
| Brazos sin objeto | **0,00 cm** |
| Longitud de los huesos | **0,00 cm** de cambio: las proporciones no se deforman |
| Tobillo respecto al suelo | 10,0 cm al andar y correr, como el actual |
| Pose T frente a brazos bajados | Mismo resultado |

Posturas: reposo, andar, correr, de lado, hacia atrás, agachado quieto y andando, linterna quieto y corriendo, objeto en la mano, usar, taquilla, contenedor, catre, derribado, arrastrarse, reanimar y cinemática final.

### 13.3 Manos

| | Copia exacta | Con agarre humano |
|---|---:|---:|
| Muñeca doblada con la linterna | 81° | 67° |
| Muñeca girada | 154° | 101°, la mitad la asume el antebrazo |
| Grosor que conserva la muñeca | 68 % | 80–85 % (modelo actual: 48 %) |
| Linterna respecto a la palma | — | 0,0 cm |

La linterna y su luz no se mueven. La muñeca del maniquí se separa 9–16 cm de la del juego mientras sujeta algo: es intencionado y **es una excepción al límite de 1 cm**.

**Mano izquierda, los 19 objetos del catálogo (maniquí masculino):** 14 quedan en la palma, a 2,1 cm o menos. **Cinco no se alcanzan** (8–10 cm): bengala, cuña, jeringa, mono de cuerda y vial. El juego los coloca a 61–63 cm del hombro. El modelo actual llega, porque su brazo mide 52,4 cm y su hombro está más adelantado; el del maniquí mide 49,5 cm. Se resuelve **dando a los personajes las medidas de brazo de §5.2**, sin tocar los objetos. Falta confirmarlo con un modelo que las cumpla.


### 13.4 Rendimiento: seis jugadores visibles, 1920×1080, juego compilado

RTX 3060 e i5-10400F, calidad «PC», sin límite de FPS, tres vueltas alternadas.

| Laboratorio (entrada, sin criaturas) | ms | FPS | peor 1 % (ms) | GPU ms |
|---|---:|---:|---:|---:|
| Sin personajes | 4,37 | 229 | 5,26 | 3,93 |
| Seis actuales | 5,45 | 184 | 6,43 | 4,66 |
| Seis maniquíes de 25.000 con LOD | 4,61 | 217 | 5,51 | 4,23 |
| Lo mismo, sin sombras | 4,58 | 218 | 5,39 | 4,20 |

- Los seis de 25.000 cuestan **0,24 ms**; los actuales, **1,08 ms**. Con 14.000 triángulos el resultado es casi igual (4,59 ms): 25.000 no es el factor limitante en este equipo.
- Quitar sombras apenas ahorra: se quedan.
- **El mínimo NO está validado.** Falta el portátil y un equipo modesto, y los personajes reales llevarán más texturas y materiales que el maniquí.

**Para medir en otro equipo:** copiar la carpeta `Builds/Esqueletos` y abrir `PruebaEsqueletos.exe`. Tarda unos dos minutos, se cierra solo y deja `rendimiento_esqueletos.txt`. En el portátil, enchufado y sin otros programas.

### 13.5 Multijugador

Procesos reales del juego compilado en el mismo PC, todos con el mismo guion: reposo, andar, correr, agacharse, sacar un objeto, esconderse, salir, derribo y reanimación.

| | 3 procesos, uno con 80 ms por sentido | 6 procesos |
|---|---|---|
| Errores | 0 | 0 |
| Tronco y piernas en todos los procesos | 0,00 cm | 0,00 cm |
| Agachado, oculto, linterna, objeto y derribado | Iguales; solo 3 muestras de retraso al esconderse | Iguales |

El adaptador no envía nada por la red. La posición de los demás jugadores va retrasada al correr, por la interpolación que ya tiene el juego.

### 13.6 Limitaciones e incompatibilidades

1. **La mano del juego no sirve tal cual para una mano con dedos.** Resuelto dentro del adaptador (T17). La muñeca sigue algo forzada con la linterna; se ajustará con el primer personaje.
2. **Brazos cortos:** con las medidas del maniquí, cinco objetos quedan fuera de la mano (§13.3). Es un requisito de modelado.
3. **Cinemática final:** `EscapeActor` borra los scripts de las copias y el cuerpo queda **congelado** (el pie se mueve 0 cm). Con el adaptador puesto en la copia se mueve bien (67 cm, separación 0,0). Obliga a cambiar ese archivo en la etapa 3 (T12): **necesita aprobación**.
4. **Cuclillas y arrastre:** la malla se estira más que la actual en cadera y rodilla (4,6 veces en el hombre y 6,2 en la mujer, frente a 2,7, en el 0,1 % de las aristas). La ropa y unos buenos pesos deben cubrirlo; hay que vigilarlo.
5. **Gesto de usar:** la mano se separa del objeto, igual que hoy. Es del animador y no se ha tocado.
6. **Al esconderse en el contenedor** los pies bajan bajo el origen del jugador, también con el modelo actual (15 cm hoy, 11 con el maniquí).
7. El maniquí masculino mide 1,824 m y supera el máximo de 1,80 m de §5.2. Los personajes deben cumplirlo.
8. `PlayerAppearance` vuelve a poner sus medidas al cambiar de aspecto: en la etapa 3 deben salir del modelo elegido.

### 13.7 Pruebas del proyecto

- **EditMode:** 411 de 411 pasan.
- **PlayMode:** 284 pasan, 5 se saltan porque piden una ventana y **3 fallan**: `TheBlowIsQuickButFair(*, AndandoYCorre)`. Son las ya conocidas y pendientes de decisión (informe 007, §35). Fallan igual en una copia sin nada de la etapa 1.
- `Player.prefab`, las cinco escenas del juego y el código existente no tienen cambios.
- Las medidas de rendimiento y la partida de seis procesos son anteriores al último ajuste del agarre de la mano izquierda; las posturas, los objetos y la partida de tres se repitieron después.

Repetir la prueba: `SkeletonPostureTests` en PlayMode. Deja medidas en `BuildLogs/esqueletos.txt` y, con gráficos, fotos en `BuildLogs/Captures/esq_*.png`.

## 14. Integración en el juego (2026-12-22)

**Rehacer un personaje**

1. `blender -b --python ArtSource/Characters/Comun/modelar.py -- <Comun> <Nombre> <trabajo.blend>`
2. `blender -b <trabajo.blend> --python ArtSource/Characters/Comun/hornear.py -- <Comun> <Nombre> <CH_Nombre.blend> Assets/_Project/Art/Characters/<Nombre> 2048` (UV, horneado, LOD y FBX)
3. `blender -b <CH_Nombre.blend> --python ArtSource/Characters/Comun/acabado.py -- <Comun> <Nombre> <salida.blend> Assets/_Project/Art/Characters/<Nombre>` (melenas, formas de la cara, ojos aparte y FBX final). Parte siempre del archivo que deja el paso 2, que no se modifica; la salida no se guarda en el repositorio.
4. En Unity: *SOMETHING WAITS / Prototipo / Poner los seis personajes en el jugador* (`CharacterModels.Install`). Solo cambia `Player.prefab` y los materiales.

**En el jugador**

- `Character/Look_<Nombre>`: un modelo por personaje, uno activo. `CharacterSkeleton` copia la postura de los 17 huesos de siempre a los 40 del modelo, después del animador y de las manos.
- `PlayerAppearance` guarda el personaje con la misma variable de red de antes (un byte, ahora de 0 a 5). Orden: Técnico, Médico, Investigador, Explorador, Comunicador, Logística. **No reordenar.**
- Cinemática final: `EscapeActor` copia la figura y borra sus scripts, y no se ha tocado. Cada copia crea un objeto aparte («Seguidor_…») que le pasa la postura y desaparece con ella.
- Primera persona: la malla del brazo es la anterior, con colores de guante y manga según el personaje.
- Niveles de detalle: completo hasta unos 8 m, 12.000 triángulos hasta unos 18 m y 4.000 después.
- Los cuerpos anteriores siguen en `Art/Models/Character.asset` y en `CharacterFactory`.

**Texturas por personaje:** ropa y cabeza a 2048 (color, relieve y máscara), más una de pelo a 1024 en Médico y Comunicador. La cabeza estaba prevista a 1024; se subió porque comparte hoja con antebrazos y accesorios.

**Comprobado:** EditMode 416 de 416. `PlayerAppearanceTests` recorre los seis andando, corriendo y agachados, y la copia de la cinemática; `CharacterLineupCaptureTests` (con `-Graphics`) los fotografía juntos en cada postura. Partida de tres procesos con el juego compilado: se ven y se mueven por red sin errores, los tres con el mismo personaje porque comparten la preferencia guardada en este equipo.

**Defectos conocidos, de cerca:** huecos oscuros en los tirantes de la Comunicadora a la altura de la cintura, extremos del fonendo y la bandolera de la Médico algo cortados, y la bata del Investigador se abre en ángulo al agacharse.

**Retoques del 2026-12-22 (tarde):**
- Selector con retrato y nombre de cada personaje (`ConnectionMenu`, `PlayerAppearance.PersonOf`, `Resources/UI/Portraits`). Los retratos se generan con `ArtSource/Characters/Comun/retratos/`.
- Espejo de cuerpo entero en la sala de aparición (`FullBodyMirror`; menú «Poner el espejo de la entrada»). Su cámara está siempre apagada y se dibuja a mano solo con el jugador delante y cerca, porque otros sistemas buscan la cámara activa. Coste en equipos modestos sin medir.
- Melenas de la Médica y la Comunicadora rehechas: raíces hundidas, más tramos por mechón, luz común a toda la melena y ningún mechón por delante de la oreja. LOD0: 25.598 y 26.631 triángulos.
- Pruebas: EditMode 416 de 416. PlayMode completo antes de estos retoques; después, solo las de personajes, manos, espejo y las que habían fallado. Siguen fallando las tres conocidas de `TheBlowIsQuickButFair(*, AndandoYCorre)`.

**Animación, gestos, pelo y linterna (2026-12-23, encargo del usuario):**
- **Linterna en el espejo y para los compañeros:** `HandRig` distingue la postura de la vista propia y la del cuerpo (`Body`). El cuerpo la lleva más baja y con el codo doblado; la luz (`Beam`) no se mueve, así que lo que alumbra cada uno no cambia. `FullBodyMirror` coloca la del cuerpo solo mientras dibuja.
- **Posturas:** cada personaje tiene la suya (tabla `WHO` de `mover.py`): peso en una pierna, separación de pies, balanceo y caída del brazo libre.
- **Gestos en reposo** (`CharacterAnimator.Gestures.cs`): doce (mirar alrededor o atrás, secarse la frente, frotarse la nuca, mirar la muñeca, ajustar la correa, mano en la cadera, golpear la linterna, mover los hombros, tocarse el oído, ajustarse las gafas, recobrar el aliento). Turnos de 9 s sacados del reloj de red y del identificador del jugador: todos ven el mismo sin enviar nada por la red. Se cortan al andar. El movimiento de cada uno está animado en Blender (apartado siguiente).
- **Cara** (`CharacterFace`, a menos de 9 m): parpadeo, mirada al compañero cercano y cejas. No hay movimiento de labios.
- **Melenas** de la Médica y la Comunicadora rehechas como volumen continuo con mechones, y sombreador propio (`CharacterHair`).
- **Ojos, cejas y gafas** con material propio que no proyecta sombra (`CharacterEyes`): bajo la linterna oscurecían la cuenca. Unity reordena los trozos de la malla al importar; `CharacterModels` reconoce el de los ojos por ser el más pequeño.
- Fotos: `CharacterLineupCaptureTests` y `FullBodyMirrorTests` con `-Graphics`.

**Movimientos animados en Blender (2026-12-23, encargo del usuario: «naturales y fluidos como en la vida real»)**

- **Fuente:** `ArtSource/Characters/<Nombre>/AN_<Nombre>.blend`, una acción por movimiento, con claves normales que se pueden retocar a mano. 23 por personaje: reposo, andar, andar deprisa, correr, agachado (quieto y andando), caído, arrastrarse, reanimar, usar, cambiar la batería y los doce gestos.
- **Crear de cero** (borra los retoques hechos a mano): `blender -b CH_<Nombre>.blend --python ArtSource/Characters/Comun/mover.py -- crear <Nombre> AN_<Nombre>.blend`
- **Llevar al juego después de retocar:** `blender -b AN_<Nombre>.blend --python ArtSource/Characters/Comun/mover.py -- exportar <Nombre> Assets/_Project/Art/Characters/<Nombre>/Movimientos_<Nombre>.bytes`. Si el archivo ya existía, no hay que tocar nada en Unity; si es nuevo, `CharacterModels.Install`.
- **Rehacer solo una parte** (desde el 2026-12-31, 28 movimientos por personaje): sobre el `AN_<Nombre>.blend` ya hecho, `mover.py -- agachado <Nombre> <AN_Nombre.blend>` rehace «Agachado», «AgachadoQuieto», «Agacharse» y «Levantarse»; `mover.py -- salto …`, «Saltar», «SaltarCorriendo» y «Aterrizar»; `mover.py -- pila …`, «Bateria» (dónde se sostiene la linterna está en `CHANGE` y, con los mismos números, en `HandRig.ChangeAt` y `ChangeTurn`; los tiempos, en `TorchBattery`); `mover.py -- correr …`, «Correr» (el pie, siempre por debajo de 85°: a 90 el juego no sabe hacia dónde apunta y la pierna da media vuelta). Los demás no se tocan. La altura del salto la pone el juego: en Blender solo se anima el cuerpo. Después, exportar.
- **Formato** `.bytes` (`SWMV`, lo lee `MotionSet`): giro de los 17 huesos y sitio de la cadera por fotograma, metros por ciclo y parte del ciclo con el pie en el suelo.
- **En el juego** (`CharacterAnimator`): `.Motion` elige y mezcla por velocidad y dirección, articulación a articulación; `.Feet` clava al suelo el pie que pisa y da pasos cortos al parar, girar o cambiar de rumbo; `.Gestures` decide cuándo toca un gesto. El brazo izquierdo se corrige para tocar de verdad la cabeza, la cadera o la linterna. Marcha atrás es la de frente al revés. **De lado y en diagonal no hay animación aparte**: son los mismos pasos a lo largo del rumbo, con la cadera girada hacia donde se va (52 %), los pies algo más y el pecho al frente. Con la linterna en la mano el tronco se balancea la mitad (`Steady`) y la mano acompaña un poco el sube y baja del cuerpo.
- **A 3,2 m/s** (la velocidad normal del juego) el cuerpo anda deprisa («Deprisa»: paso largo, talón primero, brazos sueltos). Antes hacía un trote ligero y el usuario pidió que caminara. La cadencia del sonido de pasos sale de la animación.
- **Pruebas:** `TheyMoveFluentlyWithoutSlidingOrJumping` y `GesturesFlowAndCanBeCut` (en `CharacterLineupCaptureTests`) recorren todos los movimientos con los seis y fallan si un pie apoyado resbala o un hueso cambia de giro de golpe. Con `SW_VIDEO=1` y `-Graphics` guardan los fotogramas; `FilmWalkingAndStrafing` graba solo los pasos, de frente y de perfil.

**Sin validar:** rendimiento con seis jugadores visibles en el portátil y en un equipo modesto, y partida real entre varios equipos.

## Anexo — Borradores de los seis (2026-12-22, aprobados después por el usuario)

- Fuente: `ArtSource/Characters/Comun/` (scripts de Blender); capturas: `ArtSource/Characters/Vistas/`.
- Triángulos de LOD0 (tras la corrección de fallos visuales): Técnico 23.842, Médico 24.200, Investigador 20.274, Explorador 24.738, Comunicador 24.715, Logística 20.793.
- Las capturas son de la versión detallada. Lo integrado en el juego está en §14.
- Médico y Comunicador llevan melena de hebras (`pelo.py`): en el juego, una tira por mechón con transparencia recortada.
- Médico: a petición del usuario, peinado y tonos inspirados en una foto que aportó (melena larga y lisa, castaño a rubio). La cara es propia, no un retrato.

### Correcciones tras la prueba del 2026-12-23

- **Médica:** `arms` en `acabado.py` engrosa brazo y antebrazo y reduce la mano (solo ella).
- **Brazos en primera persona:** ya no son una malla aparte. `CharacterModels.Hands.cs` toma el brazo real de cada personaje (Body_LOD0), lo cierra sobre el mango, lo suaviza y lo guarda en `Art/Characters/PrimeraPersona/FP_<Nombre>_<Lado>.asset`, con los materiales del cuerpo. Se rehace con el mismo menú que pone los seis personajes. Los materiales `M_FP_*` se han borrado.
- **Espejo:** se dibuja en `LateUpdate`, antes de que el GPU Resident Drawer (apagado desde el 2026-12-27; la precaución se conserva) actualice las mallas rígidas. Lo que lleva el jugador se excluye con un `MaterialPropertyBlock`; si no, el espejo enseña la linterna y el brazo donde los ve su dueño.
- **Sonido:** una `AudioSource` en pausa sigue ocupando voz real (hay 32). `FlickerLight` detiene los zumbidos lejanos, no los pausa. Prueba: `SoundTests.TheGameIsNotMute`.

## 15. Canal realista (2026-12-23): la Médica

> **Descartado por el usuario el 2026-12-23.** La Médica vuelve al canal de §14 (`CH_Medico.blend` → `acabado.py`). Ahí, `volume` da volumen a pecho, cadera y muslos moviendo a la vez ropa y equipo, y `front_fall` hace la melena delantera. El agarre por objeto sigue en uso, ahora en los seis (§16). La versión realista está guardada fuera del repositorio.

Sustituye al maniquí de Quaternius por una persona de **MPFB/MakeHuman**. De momento solo la Médica; los otros cinco siguen con el canal anterior hasta que el usuario la apruebe.

1. `realista.py` (con `humano.py`): crea a la persona con MPFB, le corta y simula la ropa sobre el cuerpo, le pone el equipo y guarda un `.blend` de trabajo y un `.npz` con los gestos. `RAPIDO=1` da una vista previa con menos detalle.
   `BLENDER_USER_RESOURCES=C:/Proyectos/_herramientas/mpfb/blender blender -b --python realista.py -- <carpeta Comun> Medico <trabajo.blend>`
2. `hornear.py`: detecta el canal por la colección «tiras»; texturas, tres niveles, gestos, ojos y FBX. `SIN_HORNEAR=1` reutiliza las texturas. No hace falta `acabado.py`.
   `blender -b <trabajo.blend> --python hornear.py -- <carpeta Comun> Medico CH_Medico.blend <carpeta de Unity> 2048`
3. `mover.py` crear y exportar, como en §14, y `CharacterModels.Install` en Unity.

- **MPFB no está en el repositorio** (unos 500 MB en `C:\Proyectos\_herramientas\mpfb`): MPFB 2.0.18 (GPL 3, es la herramienta y no va en el juego) y los paquetes `system_assets`, `skins01`, `skins02`, `eyebrows01` y `eyelashes01`, todos CC0.
- **Malla:** LOD0 unos 36.000 triángulos con pelo (objetivo 25.000, no es un límite), LOD1 9.800, LOD2 2.900.
- **Agarre por objeto** (`CharacterModels.Grips.cs`): la mano en primera persona se calcula en el editor para cada objeto, cerrando los dedos hasta tocar su forma real. **Las tarjetas, la credencial y la nota, no: van posadas en Blender** (2026-12-31, abajo). En la partida `PlayerAppearance` solo cambia de malla. Desde §16 lo tienen los seis. Si se cambia `Held…` de un objeto o su modelo, hay que repetir `CharacterModels.Install`.
- **Movimiento:** `mover.py` tiene más vaivén, giro de cadera y hombros, inclinación y hundimiento al pisar en andar, deprisa y carrera. Regenerado en los seis el 2026-12-23.
- **Linterna:** margen de sombra propio (`TorchShadow`); con el general, la cara se hacía sombra a sí misma.
- **Espejo:** su lámpara baja al acercarse y la luz de la linterna vuelve desde el reflejo. Junto a una pared, la mano propia baja en lugar de meterse en la cámara.

## 16. Manos (2026-12-23)

A petición del usuario, con sus imágenes de referencia: dedos separados y de distinto largo, nudillos, hueco del pulgar y uña metida en el dedo. Solo cambian las manos; cuerpo y cara siguen siendo los de §14.

- **Origen:** malla de mano de MPFB/MakeHuman (CC0), guardada en `ArtSource/Characters/Comun/Manos.blend`. La genera `manos_base.py`, que necesita MPFB; para rehacer personajes basta con el `.blend`.
- **Montaje:** `acabado.py` llama a `manos.graft` (`manos.py`): quita la mano vieja, ajusta la nueva a la muñeca, pinta su textura y la une a LOD0 y LOD1. LOD2 conserva la vieja. `LOOKS` guarda por personaje el tamaño, los guantes y las uñas (Médica, rojo cereza; Comunicadora, turquesa).
- **Huesos:** se añaden `SW_{Left,Right}{Ring,Pinky}{1,2,3}`; `Fingers` pasa a ser el dedo corazón.
- **Material:** `M_<Nombre>_Manos`, siempre el último submesh, con texturas propias de 1024.
- **Triángulos de LOD0:** Técnico 27.802, Médica 43.884, Investigador 23.956, Explorador 28.620, Comunicadora 43.439, Logística 24.675. El objetivo es 25.000 y no es un límite; falta medir los FPS.
- **Peinados (2026-12-23), en `acabado.py`:** `HAIR` guarda los valores de cada una. `bangs` hace el flequillo desde la raya; `braid`, la trenza de tres cabos con su goma. `puff`, `crown` y `flare` dan el volumen arriba, en la coronilla y bajo la oreja; `tip` limita hasta qué tono del degradado llega el flequillo. Las láminas de lejos llevan la marca de nivel 3 (solo LOD2).
- **Cara y silueta:** `features` y `close_mouth` retocan la cara de quien esté en `FACE` (solo la Comunicadora). `volume` marca el talle, entalla la pernera y da cadera a la Comunicadora.
- **Al cambiar a alguien:** repetir su retrato (`retratos/retrato.py` y `fondo.py`, que solo rehace los que encuentre), `Tools/generate-defeat-ui.py` (fotos del expediente) y `team_board` de `Tools/generate-textures.py` (corcho del Archivo médico).
- **Médica (2026-12-28), `medica.py`:** lo llama `acabado.py`. Recoloca cinturón, bandolera, botiquín y fonendo sobre el cuerpo ya con volumen (antes se atravesaban), redondea el pecho, convierte el escote en piel seguida del cuello y añade costuras, paneles, bolsillos, rodilleras y reloj. La cara no se toca. Las telas se pintan sobre las texturas que deja `hornear.py`: para repetir el paso hay que partir de ellas, no de las ya pintadas.
- **Los cinco hombres (2026-12-28), `hombres.py`:** `FACES` guarda, en milímetros, mandíbula, mentón, pómulos, nariz, cejas, ojos y orejas de cada uno; un solo campo mueve piel, ojos y gafas a la vez. `HAIR` guarda pelo, bigote, perilla o barba, hechos de mechones sueltos con su textura `T_<Nombre>_Pelo`. `high` y `arch` (entradas) tienen que coincidir con los de `look()` en `personajes.py`. Cambiar solo `FACES` o `HAIR` pide repetir el paso 3; el tono de piel, los ojos o el pelo pintado, los tres.
- **Ropa de todos (2026-12-28), `tela.py`:** último paso de `acabado.py`. Pinta costuras con pespunte, pliegues, desgaste y trama según el sitio del cuerpo, y cose bolsillos, trabillas y botones con volumen. `STYLE` dice qué lleva cada uno; la Médica solo recibe pliegues y desgaste, porque lo demás lo pone `medica.py`. También parte siempre de las texturas horneadas.
- **Silueta y pelo (2026-12-28):** a petición del usuario, pecho, cadera y glúteo de las tres mujeres se suavizan un poco (`FRONT` y `volume` en `acabado.py`, `amount` de `medica.bust`). Las melenas llevan 130 hebras finas más, solo en LOD0 (`hairs` en `HAIR`).
- **Triángulos de LOD0 desde el 2026-12-28:** Técnico 30.360, Médica 65.750, Investigador 35.352, Explorador 38.348, Comunicadora 55.839, Logística 35.571, Guardabosques 50.104, Vigía 64.306.
- **Agarre de tarjetas, posado en Blender (2026-12-31):** `ArtSource/Characters/Comun/agarre_tarjeta.py`. Puño medio cerrado, la tarjeta sobre el costado del índice y la yema del pulgar encima.
  - Crear (borra los retoques): `blender -b --python agarre_tarjeta.py -- posar <Nombre> [Credencial] [fotos]`. Sale del `CH_<Nombre>.fbx` del juego.
  - Retocar: abrir `Comun/Agarres/Tarjeta_<Nombre>.blend` (o `Credencial_…`), acción «Tarjeta», y exportar con `blender -b <ese archivo> --python agarre_tarjeta.py -- exportar <Nombre> [Credencial]`. Unity lee `Agarres/salida/*.json` al repetir `CharacterModels.Install`.
  - La tarjeta manda: todo se guarda respecto a ella. Si cambia su tamaño en la mano, `HELD` en el guion y `CardInHand` en `PrototypeAssetBuilder.Cards.cs` tienen que ser iguales.
- **Agarre:** cada dedo se cierra por separado hasta tocar el objeto, en los seis personajes. Si cambian una mano, un objeto o su `Held…`, hay que repetir `CharacterModels.Install`.

## 17. Personal de las cintas VHS (2026-12-26)

Once empleados que solo existen en las dos películas: ninguna escena los usa, así que no entran en el .exe.

1. `ArtSource/Characters/Personal/quienes.py`: cómo es cada uno. `personal.py` lo crea con MPFB (necesita `BLENDER_USER_RESOURCES`, como en §15), le hace la bata a partir de la americana y exporta el FBX. `personal_texturas.py` va aparte, con el Python normal.
2. `personal_mover.py`: 17 movimientos por persona, en el formato de `MotionSet`: hablar, apuntar, saludar, aporrear, colgar, arrastrarse… Las marchas son las de `mover.py`.
3. `brazos.py`: los brazos cruzados, cargar una caja y agarrarse a unos barrotes se posan **en Blender**, sobre el cuerpo de cada uno, y quedan en su `PE_<Quien>.blend` como acciones `SW_Cruzados`, `SW_Cargar` y `SW_Barrotes`, con pocas claves para retocarlas a mano. `personal_mover.py` exporta cualquier acción `SW_…` del `.blend` por delante de la suya. Con una carpeta en vez de `-` saca fotos sin guardar. Si se retocan a mano, no volver a pasar `brazos.py … guardar`: las rehace.
4. En Unity, en `Tests/PlayMode`: `TapeActor` (movimientos, mirada, cara, cuerpo suelto con física y manchas), `TapeCreature` (agarres que nunca estiran el brazo) y `TapeBlood` (gotas, charcos y rastros; las manchas las dibuja `Tools/make-blood.py`).

## 18. Vanesa de niña (2027-01-01)

Pedida por el usuario para la cinemática inicial del bosque, donde sale con su abuelo. No es jugable. El aspecto (unos ocho años, trenzas, chaquetón, botas de goma) está **elegido por Claude, sin confirmar**.

- `ArtSource/Characters/VanesaNina/nina.py` lo hace entero con Blender: `blender -b --python nina.py -- <ruta de la carpeta>` (unos 4 minutos). Con `mirar` delante de la ruta saca fotos rápidas en `BuildLogs/VanesaNina`; con `horneado` y `ATLAS=256`, un ensayo completo en baja. El ensayo escribe en los mismos archivos: después hay que repetir la versión definitiva.
- La cara es la de la adulta (`CH_Vigia.fbx`) llevada a proporciones de niña con un solo campo (`child`), así que conserva el parpadeo, la mirada y las cejas. Si cambia la cara de la adulta, basta con repetir el guion. También reutiliza sus manos, sus lentes y su pañuelo.
- La ropa se esculpe ahí mismo y se hornea; no hay cuerpo debajo. El pelo está en `pelo_nina.py`, y la piel y el color del pelo en `piel_nina.py`.
- Lleva los 52 huesos `SW_…` de los demás, con los mismos ejes. Sus 23 movimientos propios, ya a su talla, los hace `nina_mover.py` (`Resources/Cine/Cine_VanesaNina.bytes`).
- En Unity: menú «SOMETHING WAITS/Prototipo/Importar a Vanesa de niña» (`CharacterModels.Nina.cs`), que crea los materiales y `VanesaNina.prefab`. Comparte con la adulta el relieve de la cara y el material de las manos.

## 19. Actuación en las cinemáticas (2027-01-01)

- **Movimientos:** `ArtSource/Characters/Comun/cine.py` hace 18 por personaje, entre ellos cojear, sostener a otro, encogerse, volverse, arrodillarse y hablar por radio. Van en `CINE_<Quien>.blend` y se exportan a `Resources/Cine/*.bytes`, en el formato de `MotionSet`.
- **Objetos:** `ArtSource/Props/Cine` (mesa, sillas, platos, radio…). El menú «SOMETHING WAITS/Prototipo/Crear los decorados de las cinemáticas» monta los prefabs de `Resources/Cine`, incluida Vanesa de niña.
- **En Unity:** `EscapeActor.Motion.cs` encadena la actuación de cada fotograma (`Act`, `Mix`, `Look`, `Feel`, `Shine`, `HoldRadio`). Todo sale del instante de la película, así que es igual en todos los equipos. `FilmScript.cs` lleva el guion, `FilmCast.cs` el reparto y `FilmProps.cs` la mesa, el contador y las pisadas.
- **El exterior del laboratorio:** `ArtSource/Props/Instalacion/instalacion.py` (portón, trampilla, garita, mástil, antena, cartel y la ladera). Lo monta `PrototypeAssetBuilder.Installation.cs` a 30 m sobre la cabina. Cadáveres y muebles del Nido y Contención: `ArtSource/Props/Cadaveres` y `ArtSource/Props/Laboratorio`, montados por `PrototypeAssetBuilder.Laboratory.cs`.
- **El recuerdo:** `FilmLook.Old` gasta la imagen y `IntroHud.Flashback` cuenta los años. El pelo se asienta solo en cada corte de plano (`HairSwing.Settle`): antes recibía un latigazo y se rasgaba.
- **Para verlas en láminas:** pruebas `FilmStripLabTests` y `FilmStripForestTests` (con `-Graphics`), que dejan los fotogramas en `BuildLogs/Captures/cine`. `SW_STRIP_CAST=Tecnico,Vigia` fija el reparto; `SW_STRIP_FROM`, `SW_STRIP_TO` y `SW_STRIP_STEP`, el trozo.
