# Roles — SOMETHING WAITS

> Sistema **híbrido** (aprobado): los roles dan ventajas, no exclusividad. Ningún rol es obligatorio; la partida es viable aunque falten roles.
> Encargados por el usuario el 2026-12-23 («diseña e implementa los roles con sus habilidades») e **implementados en local; falta que los pruebe**.
> Todas las cifras están en `Data/Players/RoleSettings.asset` y son de prototipo. Decisiones oficiales en [`../DECISIONS.md`](../DECISIONS.md).

## Reglas
- El rol es el del personaje elegido en la sala previa. Como los personajes no se repiten, **cada rol es único por equipo** (antes: Comunicador y Logística repetibles).
- Habilidad con **Q**, o **↑** de la cruceta. El host comprueba y aplica. Si no sirve de nada en ese momento, avisa y no se gasta.
- Encima de la linterna, una ficha dice qué hace la habilidad. **H**, o **→** de la cruceta, la muestra y la oculta. Textos en `RoleText.cs`.
- No se usan caído, sedado ni escondido. Nada de la misión pide un rol.

| Rol | Habilidad | Espera | Ventaja | Límite |
|---|---|---|---|---|
| **Técnico** (Tomás) | Recarga de emergencia: +30 % a las linternas a menos de 6 m, la suya incluida | 90 s | Generadores: arrancan en la mitad de tiempo y con un 40 % menos de ruido | Sus pasos suenan un 15 % más |
| **Médica** (Elena) | Primeros auxilios: cura una herida (una caída más de aguante) suya o de alguien a menos de 4 m, 2 por partida. Si hay un caído a menos de 14 m, evita que se desangre durante 30 s, sin gastar usos | 60 s | Ve quién está herido cerca de ella y reanima un 40 % más rápido | Correr la cansa un 20 % antes |
| **Investigador** (Héctor) | Ilumina en el suelo las huellas a menos de 16 m durante 14 s; a menos de 6 m, además, dice hace cuánto pasó algo y hacia dónde iba. Con dos pruebas a 12 m o más una de otra, dice a todo el equipo qué criatura es | 30 s | Nota si algo ha pasado por donde pisa hace menos de 20 s | El aparato hace ruido |
| **Explorador** (Damián) | Pasos callados: 10 s con el 15 % del ruido, también corriendo | 50 s | Recupera el aliento un 60 % más rápido | Baja sin batería de repuesto |
| **Comunicadora** (Valeria) | Llamada de posición: 12 s en los que todo el equipo ve la silueta de cada uno a través de las paredes. A solas: a cuántos metros está el generador parado más cercano (en el bosque, la muestra del 07 más cercana) | 45 s | Siempre ve a los compañeros a menos de 25 m | Gasta un 8 % de su linterna |
| **Guardabosques** (Andrés), *cifras de Claude, sin confirmar* | Farol de sendero: deja un farol encendido en el suelo, 4 por partida. No se apaga y se ve de lejos | 25 s | Sus pasos hacen un 20 % menos de ruido | Se cansa un 15 % antes |
| **Vigía forestal** (Vanesa), *cifras de Claude, sin confirmar* | Ojo de venado (la semilla que se lleva contra el mal de ojo): un chiflido, la niebla se abre y durante 4 s **todo el equipo** ve una columna de luz roja donde se mueve cada cosa, hasta **25 m** (pedido por el usuario el 2027-01-01; antes 15), con los metros que faltan. No dice qué es | 50 s | Correr la cansa un 20 % menos | Arranca los generadores un 25 % más despacio |
| **Logística** (Mateo) | Suministros: deja una batería en el suelo, 2 por partida | 60 s | Baja con una batería de más | Con los huecos llenos va un 8 % más despacio |

La historia de cada personaje («Leer historia», en la sala previa) está en `CharacterStories.cs`. Textos provisionales.

### Investigador e identidad de la criatura (aprobado, D-07)
La identidad de la criatura es desconocida al inicio. El Investigador puede **identificarla reuniendo evidencias**.
- **Aprobado (D-17):** la identificación requiere **dos evidencias independientes**.
- **Primera versión (2026-12-23):** las pruebas son las huellas que deja la criatura al andar; duran 90 s. Cada criatura deja una forma distinta (`TrailPrints.cs`): es una pista, no la identificación.
- **Pendiente:** si harán falta otras evidencias o herramientas.

### Comunicador (D-11)
- **Aprobado:** su orientación es la **coordinación del equipo**. Se considerarán repetidores, señales de emergencia y gestión de comunicaciones.
- **Primera versión (2026-12-23):** llamada de posición (ver la tabla). Falta que el usuario la pruebe.
- Restricciones que el diseño debe respetar:
  - El chat de voz por proximidad existe para **todos** los jugadores; no es exclusivo del Comunicador.
  - Ninguna criatura imita voces ni manipula las comunicaciones con voces falsas.
  - Las criaturas no oyen el chat de voz (C-06).

## Ideas propuestas vinculadas a criaturas (no aprobadas)
- Técnico: sellar rejillas de conductos (contrajuego del Trepador).
- Investigador: localizar nidos y marcas de garras.
