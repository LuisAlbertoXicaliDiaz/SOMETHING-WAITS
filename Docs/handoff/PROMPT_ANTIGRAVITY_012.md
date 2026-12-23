# Encargo 012 — Antigravity: pulir los 6 personajes humanos

> **CANCELADO (usuario, 2026-12-22).** Lo sustituyen los seis protagonistas de D-25. No empezar ni continuar este encargo. Ver [`../CHARACTER_3D_PIPELINE.md`](../CHARACTER_3D_PIPELINE.md).

SOMETHING WAITS (Unity 6000.6.2f1, URP, C#). Responde siempre en español.
Carpeta: `C:\Proyectos\SOMETHING-WAITS-HUMANOID`. Rama: `proto/animacion-humanoid`.

Son Elena, Valeria, Mateo, Damián, Tomás y Héctor, los de tu `Docs/handoff/REPORT_ANTIGRAVITY_004.md`. El usuario los vio feos y decidió **conservarlos y pulirlos**: no se cambia de base ni se empieza de cero.

**Son dos fases. Haz solo la que te diga el usuario. Al acabarla, entrega el informe y las imágenes y PARA.** Sin su aprobación de la fase 1 no se toca a los otros cuatro.

## PASO 0 — Guardar lo que ya hay (solo la primera vez)
Todo tu trabajo de los personajes sigue **sin commit**.
1. `git status`. Haz un commit local con `Assets/_Project/Code/PrototypeHumanoid`, `Assets/_Project/Prototypes`, sus `.meta` y los informes 003 y 004. No incluyas `CreatureEye.mat`.
2. No unas `main` ni otra rama: esta copia es vieja y para esto no hace falta.

## REGLAS
1. Trabaja solo en tu carpeta y solo en: `Assets/_Project/Code/PrototypeHumanoid/`, `Assets/_Project/Prototypes/HumanoidAnimation/`, `ArtSource/Humanoid/` (nueva, para los `.blend`) y tu informe. No abras ni cambies `SOMETHING-WAITS-GEMINI` ni `SOMETHING-WAITS-IDEAS`.
2. No toques nada del juego: `Player.prefab`, `CharacterFactory`, `CharacterAnimator`, `PlayerAppearance`, escenas del juego, paquetes ni `Docs/DECISIONS.md`. **Meterlos en el juego no es parte de este encargo.**
3. Conserva las bases de Quaternius (CC0), los seis nombres, sus papeles, sus colores y su altura. Conserva también el esqueleto, los nombres de los huesos y el Avatar Humanoid válido.
4. Puedes usar Blender 5.3, ya instalado, para dar forma a ropa, botas, guantes y caras. No descargues modelos, texturas, animaciones ni complementos. Si crees que falta algo, dilo en el informe.
5. No copies personajes, ropa ni logotipos de otros juegos. Las caras no representan a personas reales.
6. Trajes de trabajo creíbles, sin sexualizar. Telas mates y gastadas, sin colores neón.
7. Commits locales por parte, añadiendo archivos por su nombre. Sin push, rebase, reset, clean, checkout de archivos ni stash.
8. No cierres un Unity ni un Blender que no hayas abierto tú: avisa.

## QUÉ ESTÁ MAL AHORA (visto en tus capturas)
1. **Postura.** En reposo tienen las piernas muy abiertas y los puños cerrados, como en guardia de pelea.
2. **Ropa como de goma.** El torso es un barril liso y las mangas, tubos. No hay arrugas, caída, cremalleras, botones, solapas ni bolsillos de verdad.
3. **Trama enorme.** La tela parece un jersey de punto grueso. De cerca se ve estirada y con un corte vertical en el centro del pecho.
4. **Cuello.** Es un aro ondulado y rígido, separado de la piel, con el borde en zigzag. Parece una caja.
5. **Hombros y mangas.** La unión se marca como un corte y el hombro parece una hombrera.
6. **Caras repetidas.** Los cuatro hombres tienen la misma cara, y las dos mujeres también. Solo cambian pelo, barba y color. Todos fruncen el ceño, con cejas gruesas que parecen pegadas.
7. **Pelo rapado** (Damián y Héctor): parece un gorro pintado, con el borde recto.
8. **Botas:** acaban en punta y no tienen suela ni cordones. **Guantes:** puños cerrados sin costuras ni dedos bien definidos.
9. **Chalecos y equipo:** los tirantes son cajas que flotan sobre el hombro. Los equipos de la espalda no tienen correas.
10. **Conjunto:** se ven de dibujo animado al lado de las criaturas y del laboratorio, que son sucios y detallados.

---

# FASE 1 — Muestra: Elena y Mateo

Deja terminados solo estos dos. Parte de su última versión (sección 8 del informe 004): su silueta delgada y su altura se quedan.

1. **Postura relajada.** Pies a la anchura de la cadera y algo abiertos, rodillas sueltas, brazos colgando cerca del cuerpo, dedos medio doblados y hombros bajos. Respiración y pequeños cambios de peso. Elena y Mateo no hacen lo mismo ni van a la vez.
   - Hazlo sobre el clip actual, sin modificar `UAL1_Standard.fbx`: un clip nuevo tuyo o un ajuste por encima. Los pies no patinan ni se hunden.
   - Al andar, las piernas tampoco van abiertas.
2. **Ropa.** Volumen y arrugas donde el cuerpo las hace: codos, axilas, cintura sobre el cinturón, ingle, detrás de las rodillas y pantalón sobre la bota. Las grandes, en la malla; las pequeñas, en el mapa de normales.
   - Elena: bata de laboratorio con solapas, botones, bolsillos y abertura detrás, sobre una prenda interior visible en el cuello.
   - Mateo: chaqueta de trabajo con cremallera, cuello que cae, puños, bolsillos con tapa y correas de verdad para los tanques de la espalda.
   - Trama fina que no se distinga a más de un metro, costuras en su sitio, suciedad y desgaste en puños, rodillas y bajos. Sin cortes ni estirones.
3. **Cuello y hombros.** El cuello de la prenda se apoya en la nuca y cae por delante, con grosor y borde limpio. La manga nace del hombro con su costura, sin escalón.
4. **Botas y guantes.** Bota de trabajo con puntera redonda, suela con dibujo y tacón, lengüeta, ojales y cordones. Guante con cinco dedos separados, costuras y puño; la mano se abre y se cierra bien.
5. **Caras.** Cambia la forma, no solo el color: mandíbula, nariz, pómulos, labios, ojos y orejas. Expresión neutra y cansada, sin ceño fruncido. Cejas más finas y pegadas a la piel. Piel con poros, ojeras, algo de suciedad y edad creíble. Elena, unos 35 años; Mateo, unos 28.
   - Pelo con mechones y nacimiento irregular, sin casco. No atraviesa el cuello de la ropa.
6. **Estilo.** Realista y gastado, a juego con las criaturas y el laboratorio. Compruébalo con la luz oscura, no solo en estudio.

**Límites técnicos por personaje:** hasta 45 000 triángulos en total, hasta 6 materiales, texturas de hasta 2048 y como mucho 4 huesos por vértice. Un solo esqueleto. Escala 1 y mirando a +Z.

**Comprobaciones:**
- Mira tú las imágenes antes de entregar. Si un defecto de la lista se sigue viendo, corrígelo.
- Los 11 estados que ya tienes: reposo, reposo con linterna, andar, trote, correr, agachado quieto y andando, usar, coger, arrodillado y caída. Sin piel asomando, tela atravesada ni piezas flotando.
- Entra en Play y prueba los cambios entre animaciones, que en el informe 004 quedó sin hacer.
- Consola sin errores. Avatares válidos.

**Imágenes** en `Docs/handoff/images/012/`, a 1440×810 y con la misma cámara que las anteriores:
- antes y después de cada uno: frente, perfil, espalda y primer plano de la cara;
- detalle de botas, guantes y cuello;
- andando, agachado y usando algo;
- los dos juntos con la luz oscura del laboratorio.

**PARA aquí.** El usuario mira las imágenes y decide.

---

# FASE 2 — Los otros cuatro (solo con la fase 1 aprobada)

Aplica a Valeria, Damián, Tomás y Héctor lo aprobado en la fase 1 y los cambios que haya pedido el usuario. Los mismos límites, comprobaciones e imágenes.

- **Cuerpos distintos:** Valeria, baja y ágil; Damián, alto y ancho; Tomás, mayor, algo encorvado y con barriga; Héctor, fuerte y recto. Sin músculos de superhéroe.
- **Caras distintas:** en gris, sin pelo ni color, se tiene que distinguir a los seis. Incluye esa imagen de las seis cabezas juntas.
- **Edades aproximadas:** Valeria 30, Damián 42, Tomás 60 y Héctor 48.
- **Pelo rapado** de Damián y Héctor: pelo corto con borde natural, no un gorro.
- **Ropa:** Valeria, chaqueta corta remangada y chaleco con tirantes que se apoyan en el hombro. Damián, overol de una pieza con cremallera y mangas enrolladas de verdad. Tomás, parka acolchada con costuras y capucha caída; el respirador se ajusta a la cara con sus correas. Héctor, chaqueta y chaleco protector con cierres laterales.
- **Posturas en reposo** diferentes y sin ir a la vez.
- Imagen de los seis juntos: en estudio, a oscuras y andando. A 8 metros y con poca luz se reconoce quién es cada uno por la silueta.

---

# INFORME
`Docs/handoff/REPORT_ANTIGRAVITY_012_FASE_1.md` (o `_FASE_2`): qué cambiaste, archivos, triángulos, materiales y texturas de cada personaje, qué comprobaste de verdad y qué no, defectos que siguen y ruta de las imágenes. Incluye qué haría falta después para meterlos en el juego (color de cada jugador, brazos en primera persona, objetos en la mano, cojear y arrastrarse, que no tienen animación), **sin hacerlo**.
