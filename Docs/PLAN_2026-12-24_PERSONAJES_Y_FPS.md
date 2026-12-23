# Plan para el 2026-12-24: rehacer personajes, agarre, animaciones y FPS

Encargado por el usuario el 2026-12-23 tras probar en el editor. **En marcha desde el 2026-12-23:** pasos 1–6 hechos en local solo con la Médica; falta su visto bueno para el 7. Capturas en `BuildLogs/Captures/revision_2026-12-23/` (no van a git).

## Lo que dijo
- Los modelos siguen sin convencerle; el cabello y los brazos se ven mal.
- La forma de coger las cosas no se ve bien.
- Las animaciones al correr y moverse son «muy planas».
- En el espejo, de cerca, se ve mal.
- Los FPS «siguen cayendo horrible». Quiere todo rehecho y mejorado de una vez.

## Lo que se ve en sus capturas
1. Lanzadardos (99 FPS): la mano izquierda queda detrás de la empuñadura y los dedos no la rodean. Los brazos son tubos lisos y muy claros, sin forma de antebrazo.
2. Espejo de cerca (40 FPS, panel F3 abierto): muñeca de la linterna doblada casi 90°; cara a oscuras con brillos quemados; pelo como un casco; bordes de sierra; delante de la cámara hay una pieza gris enorme sin identificar.

## Causas
- **Modelos (comprobado):** los seis parten del maniquí CC0 de Quaternius, sencillo y estilizado, deformado con scripts (`cuerpo.py`). Retocar no basta.
- **Agarre (comprobado en el código):** una sola postura de mano, pensada para un mango cilíndrico, sirve para la linterna y para todos los objetos.
- **FPS (medido después):** la caída a 40 era la pared deformable del Residente, no el espejo (unos 2 ms). Con su malla calculada en paralelo, unos 116 FPS en el mismo punto. Hipótesis inicial: el espejo dibuja la sala otra vez a 1080 de alto. Pueden contar también el panel F3, el propio editor y las sombras. Hay que medir antes de tocar.

## Orden
1. **Guardar** el estado actual para poder volver atrás (el commit necesita su permiso).
2. **FPS:** medir en los mismos puntos con espejo sí/no, F3 sí/no y personaje sí/no, y arreglar lo que más pese. Comparar antes y después.
3. **Un solo personaje primero: la Médica.** Cuerpo de base realista, manos y brazos con anatomía, pelo en mechones, piel con mejor textura. Enseñarle fotos **dentro del juego**, de cerca y con la linterna. Conservar vestuario, melena larga y lisa de castaño a rubio y cara aprobada tanto como permita la base nueva.
4. **Agarre por objeto:** linterna, empuñadura de pistola, caja o batería, tarjeta y palanca. Muñeca recta en primera persona y en el espejo.
5. **Movimiento:** más peso, giro de cadera y hombros, brazos, inclinación al arrancar, frenar y girar. Valorar captura de movimiento libre en vez de animar a mano.
6. **Espejo de cerca:** luz de la cara, bordes, y que nada tape la cámara.
7. Con su visto bueno, pasar a los otros cinco.

## Hecho cuando
- El usuario aprueba la Médica en el juego antes de repetirlo en los demás.
- Junto al espejo no hay una caída fuerte; objetivo general, 60 FPS a 1080p.
- Se comprueba mirando fotos de cerca en el juego, no solo con pruebas en verde.

## Necesita su permiso
- Descargar una base humana realista y gratuita para Blender, y quizá capturas de movimiento libres. Decir antes nombre, origen, tamaño y licencia.

## Base elegida (descargada el 2026-12-23 con su permiso)
MPFB, la versión de MakeHuman para Blender. Unos 498 MB.

| Archivo | Origen | Tamaño | Licencia |
|---|---|---|---|
| MPFB 2.0.18 (extensión) | extensions.blender.org | 43,8 MB | Programa GPL 3; no va dentro del juego |
| `makehuman_system_assets_cc0.zip` | files.makehumancommunity.org | 267,7 MB | CC0 |
| `skins01_cc0.zip` (pieles de mujer) | files.makehumancommunity.org | 99,4 MB | CC0 |
| `skins02_cc0.zip` (pieles de hombre) | files.makehumancommunity.org | 72,6 MB | CC0 |
| `eyebrows01_cc0.zip` | files.makehumancommunity.org | 10,9 MB | CC0 |
| `eyelashes01_cc0.zip` | files.makehumancommunity.org | 3,3 MB | CC0 |

Descartados: `hair02` y `hair03` (CC-BY, obligan a citar al autor) y `hair01` (217 MB, casi todo sencillo y estilizado). El pelo se hace aparte.
Comprobar al instalar: que MPFB funcione en Blender 5.3 (anuncia «4.2 y posteriores»).

## Límites que siguen
No tocar `EscapeActor`, red ni cámara; él compila el `.exe`; pocas pruebas y solo de lo tocado; nada a `main` ni a GitHub sin permiso.
