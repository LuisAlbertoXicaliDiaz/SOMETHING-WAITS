# Encargo 013 — Antigravity: el escáner y la muestra 07

SOMETHING WAITS (Unity 6000.6.2f1, URP, C#, NGO, host autoritativo). Responde siempre en español.
Carpeta: `C:\Proyectos\SOMETHING-WAITS-IDEAS`. Rama: `gemini/ideas-009`.

Tres partes: arreglar el escáner de Dirección, dar utilidad al vial mientras lo llevas y contar mejor su historia. Hazlas en orden, con un commit local por parte. Al acabar, entrega el informe y PARA.

## PASO 0
1. `git status` y `git log --oneline -1`. Claude ya dejó la rama al día con lo último. Si no existe `World/Extraction/EscapeActor.cs`, para y avisa.
2. No guardes en ningún commit los materiales de `Art/Materials` ni `UniversalRenderPipelineGlobalSettings.asset`: Unity los ensucia solo.

## REGLAS
1. Lee `AGENTS.md` y `Docs/DECISIONS.md` (sobre todo D-07, D-16, D-18, D-20 y D-22).
2. Trabaja solo en tu carpeta. No abras ni cambies `SOMETHING-WAITS-GEMINI`.
3. No toques `Creatures/**`, `WallResidentBuilder.cs`, la cámara y los tiempos de `EscapeCamera`, ni `Docs/DECISIONS.md`. Lo que haya que apuntar en decisiones va en el informe.
4. El cliente solicita; el host valida y aplica. Todos ven lo mismo, también quien se reconecta.
5. El vial sigue siendo **un solo objeto obligatorio**, en la nevera y con el mismo rol, identificador y reparto. No cambia ningún otro objeto ni las etapas de la misión.
6. Valores en ScriptableObject. Lógica pura separada de MonoBehaviour. Sin paquetes, voces ni recursos externos. Modelos y sonidos por código; los sonidos nuevos, en `Docs/AUDIO_SOURCES.md`.
7. Regenerar solo con `PrototypeAssetBuilder.BuildLabOnly` y **justo después** `WallResidentBuilder.Build`. Nunca `BuildAll`.
8. Cambios mínimos. Commits por nombre de archivo. Sin push, rebase, reset, clean, checkout de archivos ni stash. No cierres un Unity que no hayas abierto tú.

---

# PARTE 1 — El escáner está encima de un cadáver

**Qué se ve:** del mueble del escáner salen dos piernas y un brazo, con el charco de sangre debajo.

**Causa, ya comprobada:** `BuildDirector` (`PrototypeAssetBuilder.Upper.cs`) sienta un cadáver con `H.Seated` en `U(28.6, 9.82)`, contra la pared. Ese cuerpo no tiene colisionador. `BuildScanner` (`PrototypeAssetBuilder.Containers.cs`) busca hueco con `FindFurnitureSpot`, que solo ve colisionadores: cree que el sitio está libre y lo pone en (28.3, 4, 9.5), a 44 cm.

**Arreglo:**
1. Cadáver y escáner separados, con sitio para usarlo de pie. Mejor el escáner bien puesto en la pared y el cuerpo a su lado, a un metro o más, como si hubiera muerto intentando llegar.
2. El charco y la salpicadura van con el cuerpo, no con el escáner. El escáner no tapa los dibujos de la pared, las notas, las puertas ni la salida de emergencia.
3. Que no se repita: el buscador de sitio tiene que conocer los cuerpos del decorado (`H.Seated`, `H.Sprawled`). Usa zonas reservadas del constructor. **No les añadas colisionadores al juego**, porque cambiarían el paso de jugadores y criaturas. Los demás muebles no deben moverse: compara sus posiciones antes y después.
4. **Aviso engañoso:** con el vial en otro hueco del inventario, el escáner sigue diciendo «Requiere: Vial de muestra», aunque pulsar E funciona. Si lo llevas en cualquier hueco debe decir «Analizar la muestra». El aviso se calcula para el jugador local con su propio inventario. Arréglalo solo en el escáner y di en el informe en qué otros sitios pasa igual.
5. La cinemática final empieza mirando al escáner (`ScannerAnchor`): comprueba que ese plano sigue bien.

---

# PARTE 2 — Para qué sirve el vial

Hoy se coge, se mete y ya está. Ahora **la muestra está viva y reacciona a lo que hay cerca**, y eso obliga a decidir: conservarla como aviso o entregarla y avanzar.

**En la mano: detector**
- Con el vial **en la mano**, el líquido reacciona a la criatura más cercana, también a través de paredes, techos y conductos:
  - lejos: quieto, verde apagado;
  - media: burbujea despacio y brilla algo más;
  - cerca: se agita, se oscurece y tintinea contra el cristal.
- Distancias iniciales para «media» y «cerca»: Fácil 18 y 9 m, Normal 15 y 7, Difícil 12 y 6, Pesadilla 9 y 5.
- **No dice dónde está, cuál es ni cuántas hay.** Ni flechas, ni números, ni texto. La reacción es igual con las seis.
- Tarda 1–2 s en cambiar y tiene margen para no parpadear en el límite.
- Es poco fiable a propósito: cuenta en línea recta, así que reacciona igual si está en el piso de arriba.
- El precio: ocupa la mano y, al analizarlo, lo pierdes. Guardado en el inventario no avisa.
- El tintineo y el brillo no son estímulos para las criaturas. Con «Reducir parpadeos» el brillo cambia despacio. Con subtítulos activos, «Tintineo de cristal», solo para quien pueda oírlo.
- El host calcula el nivel (0, 1 o 2) y replica solo ese nivel, nunca la distancia. Los compañeros lo ven en la mano de quien lo lleva. Los espectadores no reciben información extra (D-16).
- Mira antes `ThreatSense` y `HeldItemVisuals`: el latido y el silencio que ya existen se quedan igual.

**En el escáner: análisis**
- Al meterlo empieza un análisis de **12 s**: zumbido, luz que recorre el tubo y barra en la pantalla. No hace falta quedarse.
- Hace ruido al empezar y al terminar, como estímulos normales del host y con la fuerza en el ScriptableObject. Que atraiga, pero que no sea una condena.
- Solo al terminar cuenta como analizado y da paso al ascensor. No se cancela ni se pierde si quien lo puso muere, se desconecta o cambia el anfitrión de vista. Quien se reconecta ve el análisis por donde va.
- Se puede analizar antes de encender los generadores, como ahora.
- `IsScanned`, `IsLocked` y la energía deben seguir siendo coherentes con `LabMission`. Si el objetivo ya es analizar la muestra, durante esos 12 s dice «Espera a que termine el análisis».
- Pantalla: ámbar en espera, barra durante el análisis y verde al terminar.

---

# PARTE 3 — La historia de la muestra 07

**Idea central:** la muestra salió del **Sujeto 07**, el de la hoja clínica del Quirófano («Hora 5: abre los ojos»). El director quitó el fusible para que nada saliera. El ascensor no se abre sin analizarla porque es su último filtro: comprueba **qué está a punto de salir**.

1. **Etiqueta** del vial, legible al tenerlo en la mano: «MUESTRA 07 · NO AGITAR» y, a mano, «no está muerta».
2. **Nota nueva en Muestras**, cerca de la nevera pero sin decir dónde está el vial. Cuenta que el líquido se movía cuando algo pasaba por el pasillo y que acabaron llevándolo encima para saber cuándo callarse. **Enseña a usar el detector sin explicarlo como un tutorial.**
3. **Nota junto al cadáver** de Dirección. Era quien llevaba la muestra. Quiso analizarla antes de irse y no llegó. Explica por qué el ascensor la exige.
4. **Resultado en la pantalla** al terminar, y se puede volver a leer con E:

   > MUESTRA 07 · ANÁLISIS COMPLETO
   > Tejido: humano.
   > Estado: vivo.
   > Coincidencias en el edificio: {jugadores que siguen en la partida + 1}
   > Salida autorizada.

   El número se fija en el host al terminar. No lo expliques en ningún sitio: el jugador tiene que darse cuenta de que sobra uno.
5. **Informe final** (`NetworkIncidentReport`): una línea con quién analizó la muestra.

Las notas nuevas siguen el tono de las que hay en `PrototypeAssetBuilder.Notes.cs`: cortas, de alguien que trabajaba allí, con una pista cierta. Ninguna nombra a la criatura de la partida ni da la posición de un objeto (D-07). No contradigas la nota «Último informe del director».

---

# PRUEBAS
- **EditMode:** nivel según distancia y dificultad, margen y retardo; tiempo del análisis; texto y número del resultado. Una prueba que falle si un mueble o el escáner invade un cuerpo del decorado.
- **PlayMode:** el vial avisa en la mano y no en el inventario; no avisa después de entregarlo; el ascensor no responde a mitad del análisis y sí al final; quien lo puso se desconecta y termina igual; alguien entra a mitad y lo ve bien; aviso correcto con el vial en otro hueco.
- Actualiza `ContainerTests` y `LabMissionTests`, que esperan que el análisis sea inmediato, sin quitarles comprobaciones.
- Pasa EditMode completo y, en PlayMode, `ContainerTests|LabMissionTests|EscapeTests|HeldItemTests|InventoryTests|UpperFloorTests|WallResidentTests`. Tres pruebas `TheBlowIsQuickButFair` ya fallaban: no las toques.
- **Capturas**, y míralas tú: el escáner y el cadáver desde la puerta y de cerca, los tres niveles del vial en primera persona, la pantalla en sus tres estados, las notas y el primer plano de la cinemática final.

# INFORME
`Docs/handoff/REPORT_ANTIGRAVITY_013.md`: qué cambiaste, archivos, valores elegidos, resultados de las pruebas, qué falta probar con dos jugadores reales, qué apuntar en `DECISIONS.md` y dudas para el usuario.
