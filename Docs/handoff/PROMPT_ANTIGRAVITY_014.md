# Encargo 014 — Antigravity: misiones sorpresa, entrega 1 («La camioneta no arranca»)

- **Destinatario:** Antigravity · **Estado:** abierto · **Fecha:** 2026-12-31

SOMETHING WAITS (Unity 6000.6.2f1, URP, C#, NGO, host autoritativo). Responde siempre en español.
Carpeta: `C:\Proyectos\SOMETHING-WAITS-GEMINI`. Rama: `gemini/misiones-sorpresa`.

Claude hace los modelos en Blender y consigue los sonidos grabados. Tú haces todo lo demás: código, pruebas, textos en pantalla y colocarlo en el bosque.

## PASO 0
1. `git status` y `git log --oneline -1`. Tienes que estar en `gemini/misiones-sorpresa`, sobre `85993d4`. Si no, para y avisa.
2. Comprueba que existe `ArtSource/Props/PiezasCamioneta/salida/PiezasCamioneta.bin`. Si no está, para y avisa.
3. Verás sin guardar los modelos, los siete sonidos, el diseño, el plan y este encargo: los dejó Claude. Ábrelo una vez en Unity para que cree los `.meta` y guarda todo eso en un primer commit, «Piezas de la camioneta y plan de las misiones sorpresa». La primera apertura tardará.
4. Lee, en este orden: `AGENTS.md`, `Docs/design/MISIONES_SORPRESA.md` y `Docs/design/MISIONES_SORPRESA_PLAN.md`.

## QUÉ HACER
Las **tareas 1 a 6 del plan**, en orden y con un commit local por tarea. El plan dice los archivos, los nombres, los valores, los textos y las pruebas de cada una. Al acabar la 6, escribe el informe y PARA. No empieces las otras tres misiones.

## REGLAS
1. Trabaja solo en tu carpeta. No abras ni cambies `SOMETHING-WAITS-MAPA`: ahí trabaja Claude.
2. No toques `ArtSource/**`, `Assets/_Project/Art/Models/**` (salvo los `.meta` y `.mat` que cree Unity), `Assets/_Project/Resources/Audio/**` (igual: solo los `.meta`), `Tools/audio/**`, `Docs/AUDIO_SOURCES.md` ni `Docs/DECISIONS.md`.
3. **Ningún modelo hecho por código** para lo que ya viene de Blender, y **ningún sonido generado por código**: el usuario no los quiere. Si falta uno, pídelo en «Peticiones», al final del plan, y sigue con lo demás.
4. **Usa lo que ya hay** antes de crear algo parecido:
   - piezas que se encuentran: `NetworkSpecimen`
   - mantener pulsado: `CellPadlock` y `HoldHud`
   - filas bajo el objetivo: `ErrandHud`
   - avisos: `PlayerFeedback.ShowInfo` y `NoticeHud`
   - ruido que atrae criaturas: `StimulusService` y `NetworkGenerator`
   - modelos de Blender en la escena: `BakedProps` y `PrototypeAssetBuilder.ForestPower.cs`
5. No cambies el comportamiento de ninguna criatura ni la cinemática final.
6. No instales paquetes ni descargues nada.
7. Si una medida o un nombre del plan no encaja, no lo cambies por tu cuenta: apúntalo en «Peticiones» y dilo en el informe.
8. No declares probado lo que no hayas ejecutado. Si una prueba falla, copia el error.

## ENTREGA
`Docs/handoff/REPORT_ANTIGRAVITY_014.md` con: commits, archivos cambiados, resultado exacto de las pruebas de cada tarea, las tres capturas de `BuildLogs/Sorpresa/`, qué no se ha podido probar (sobre todo con dos equipos) y las peticiones para Claude.
