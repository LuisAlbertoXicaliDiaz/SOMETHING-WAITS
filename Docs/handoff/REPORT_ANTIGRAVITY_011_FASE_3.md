# Informe — Encargo 011, FASE 3 (Cinemática final + detalle de bengala en mano)

Rama: `gemini/ideas-009` · Carpeta: `C:\Proyectos\SOMETHING-WAITS-IDEAS` · Fecha: 2026-12-22

---

## 1. Archivos nuevos y cambiados

### Tarea 1 (commit separado `cb487cd`)
- `Assets/_Project/Code/Inventory/Network/HeldItemVisuals.cs` — Chispas (`ChispasMano`) y humo (`HumoMano`) saliendo de la punta de la bengala encendida en la mano (pocas partículas, sin tapar la vista en primera persona, materiales URP propios sin rosa, visibles también en tercera persona en los compañeros y apagados de inmediato al soltar/lanzar/apagarse).

### Fase 3 — Nuevos
- `Assets/_Project/Code/World/Extraction/EscapeCreatureTracker.cs` — Registro en el host de las criaturas que han aparecido y la última que persiguió a alguien (sin acoplar `World` con `Creatures`).
- `Assets/_Project/Code/Tests/EditMode/World/Phase3EscapeTests.cs` — Pruebas EditMode de selección de criatura (última persecución > primera que salió > Rastreador) y mapeo de las 6 criaturas.

### Fase 3 — Modificados
- `Assets/_Project/Code/World/Extraction/EscapeSequence.cs` — Duración 34 s (≤ 38 s), replicación de `CreatureIndex` (`NetworkVariable<byte>`) para que host y clientes vean la misma criatura, y `TotalPlayersAtEscape` calculado en el momento de escapar (nunca al inicio de la partida).
- `Assets/_Project/Code/Creatures/Core/Runtime/CreatureSpawner.cs` y `CreatureAgent.cs` — Aviso a `EscapeCreatureTracker` al aparecer y al entrar en persecución/ataque.
- `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Escape.cs` — Rellano cerrado sin vacío azul (paneles laterales de cierre), muro frontal del foso bajo el umbral, hueco de 30 m iluminado con lámparas cada 3 m a ambos lados + cables + vigas cada 2 m + luces potentes en el techo de la cabina (visible en calidad Baja), 6 huecos sin solape (`0,88 m × 1,0 m`), copias solo visuales de las 6 criaturas (el Dweller con cuerpo entero sin `ResidentWallBody`), exterior más iluminado y edificio de superficie con ventana roja + silueta de remate.
- `Assets/_Project/Code/World/Extraction/EscapeCamera.cs` — Activación de la criatura real de la partida; animación procedimental de patas, brazos y garra metiéndose por la rendija antes de que las puertas la empujen fuera y la golpeen; abolladura creciente; personajes que respiran, se sobresaltan con cada golpe, se miran y salen andando a la lluvia (compañero ayudando a otro si son ≥ 2, mirada atrás si sale solo, hueco visible si faltó alguien, paso escalonado sin rozar marco con 6); subida rápida acompañando la cabina; plano limpio desde el fondo con sonido suave de la criatura; remate de edificio desde lejos con luz roja en ventana y silueta; respeto completo de `AccessibilityPreferences.MotionScale` y `ReduceFlicker`; limpieza total al omitir en cualquier momento.
- `Assets/_Project/Code/UI/Prototype/EscapeHud.cs` — Subtítulos secos respetando `HudSkin.TS(...)` (Normal, Grande, Muy grande), corte limpio al plano final y conteo en vivo con `TotalPlayersAtEscape`.
- `Assets/_Project/Code/Tests/PlayMode/EscapeTests.cs` — Pruebas de las 6 criaturas, omisión limpia en distintos momentos, total de jugadores al escapar y capturas automáticas de las 6 criaturas y de 1, 2 y 6 personajes.
- Regenerados en orden `BuildLabOnly` → `WallResidentBuilder.Build`: `Lab_01.unity`, `Lab.asset`, `NavMesh_Lab.asset`, `WallPatches_Lab.asset`.

---

## 2. Pruebas ejecutadas

- **PlayMode Tarea 1 (`Phase2SupportItemsPlayModeTests`):** **5 / 5** pasadas, 0 fallos, 0 omitidas.
- **EditMode completo (`Tools\run-editmode-tests.ps1`):** **392 / 392** pasadas, 0 fallos, 0 omitidas (incluye `Phase3EscapeTests`).
- **PlayMode Fase 3 (`-Platform PlayMode -Graphics -Filter "EscapeTests|IntroTests|LabMissionTests"`):** **18 / 19** pasadas, **0 fallos**, 1 omitida (`IntroTests.CaptureIntroAndNote`, ignorada por diseño en batchmode).
  - `EscapeTests`: **3 / 3** pasadas, 0 fallos.
  - `LabMissionTests`: todas pasadas, 0 fallos.
- **Capturas revisadas manualmente (20 imágenes en `BuildLogs/Captures/p3_*.png`):**
  - Las 6 criaturas en el rellano (`p3_0_rastreador_lunge` .. `p3_5_cabrio_lunge`) y en el fondo del hueco (`p3_0_rastreador_pit` .. `p3_5_cabrio_pit`).
  - Subida por el hueco (`p3_shaft`) y remate del edificio con ventana roja y silueta (`p3_finale`).
  - 1, 2 y 6 personajes dentro de la cabina (`p3_p1_in`, `p3_p2_in`, `p3_p6_in`) y saliendo a la lluvia (`p3_p1_out`, `p3_p2_out`, `p3_p6_out`).
  - Tras la primera revisión se corrigieron tres detalles y se volvieron a capturar y verificar: muro bajo el umbral del foso, silueta de cabeza y hombros tras la ventana roja, y salida escalonada de 6 personajes sin rozar el marco.

---

## 3. Qué no se ha comprobado y qué necesita dos jugadores

- **Cliente remoto real conectado al host tras abrir la partida:**
  - Sincronización visual en un segundo equipo real viendo la misma `CreatureIndex`, los mismos votos y el mismo momento de la cinemática (la replicación usa `NetworkVariable<byte> creatureIndex`, `NetworkVariable<double> startedAt`, `NetworkVariable<int> players` y `NetworkVariable<int> totalAtEscape`, actualizados en el momento de escapar).
  - Chispas y humo de la bengala encendida vistos en tercera persona en la mano de otro jugador conectado en red (el código de `HeldItemVisuals` corre para todos los jugadores según `inventory.IsHoldingLitFlare` replicado).
  - Calidad gráfica **Baja** en el Editor/build jugable: las luces emisivas, franjas amarillas y luz de techo de la cabina se han diseñado para leerse sin depender de múltiples luces dinámicas, pero conviene confirmarlo visualmente en una sesión real con calidad Baja.

---

## 4. Valores de balance elegidos

- **Duración total:** `34,0 s` (dentro del máximo de 38 s).
  - `0,0 – 3,2 s`: escáner con vial.
  - `3,2 – 9,2 s`: rellano, carrera de la criatura (`5,3 – 6,65 s`), garra por la rendija (`6,45 – 7,10 s`), cierre y primer golpe (`7,25 s`).
  - `9,2 – 13,6 s`: interior de la cabina, golpes (`9,6 / 10,6 / 11,7 / 12,5 s`), abolladura creciente y arranque (`13,0 s`).
  - `13,6 – 17,4 s`: subida por el hueco acompañando a la cabina.
  - `17,4 – 20,8 s`: fondo del hueco con la criatura entera y sonido suave (`volumen 0,26`).
  - `20,8 – 29,4 s`: exterior bajo la lluvia, puertas abren (`21,8 – 23,2 s`), silencio (`23,2 – 24,0 s`) y salida andando (`24,0 – 29,4 s`).
  - `29,4 – 34,0 s`: edificio desde lejos, luz roja y silueta en la ventana (`30,8 s`), fundido a negro (`32,4 – 34,0 s`).
- **Bengala en mano (`HeldItemVisuals`):** chispas `12/s` (máx 24, tamaño `0,015`, vida `0,30 s`), humo `4,5/s` (máx 16, tamaño `0,055`, alfa `0,18`).

---

## 5. Dudas para el usuario y notas para `Docs/DECISIONS.md`

- **Para apuntar en `Docs/DECISIONS.md`** (no editado por regla): actualizar la duración de la cinemática final en D-20 de 30 s a 34 s con la criatura real de la partida y plano final de remate exterior.
- **Duda opcional:** en el plano de la ventana roja final, ¿prefieres que la silueta se quede quieta mirando desde el cristal o que cruce despacio detrás de la ventana (como está ahora)?
