# Encargo 010 — Antigravity: cierre del 009, integración con Bioterio/Sótano, mapa y ambiente

ENCARGO 010. Ya puedes usar Unity, pero solo en C:\Proyectos\SOMETHING-WAITS-IDEAS (rama gemini/ideas-009). No abras ni edites C:\Proyectos\SOMETHING-WAITS-GEMINI ni cierres su Unity: estoy jugando ahí. Responde en español y guarda primero este encargo en Docs/handoff/PROMPT_ANTIGRAVITY_010.md.

Siguen las reglas del encargo 009, salvo dos: ahora SÍ puedes editar los PrototypeAssetBuilder, ConnectionMenu.cs y LabMission.cs, y regenerar el laboratorio en esta carpeta.

## PASO 1. CERRAR EL 009
- Compila, pasa EditMode completo y tus pruebas PlayMode con -Filter. Corrige lo que falle.
- Haz commit local añadiendo los archivos por su nombre.

## PASO 2. TRAER EL BIOTERIO Y EL SÓTANO
- Con todo guardado en commits: git merge gemini/pruebas (debe incluir el commit 2062eab). Te autorizo este merge, ninguno más.
- Si hay conflicto en Lab_01.unity, Lab.asset o NavMesh_Lab.asset, quédate con la versión de gemini/pruebas. Si lo hay en código, conserva los dos cambios. En CreatureSenses.cs deben quedar PreyInHideout y HasLineOfSight.

## PASO 3. NOMBRE Y MENSAJE
- El objeto se llama «Desarmador». En los textos que ve el jugador no puede poner «destornillador» (revisa NetworkMotionSensor). No cambies nombres de código como Screwdriver.
- Al faltar una herramienta o tarjeta sale en rojo «Cerrada con llave», y confunde. Debe decir «Te falta: Desarmador», «Te falta: Pinzas», etc. Si hacen falta varias cosas, nombra solo las que faltan. Usa los datos de KeyLock, sin que World dependa de Inventory. «Cerrada con llave» queda solo para lo que no tenga KeyLock.
- El host sigue decidiendo; esto solo cambia el texto. Añade pruebas.

## PASO 4. COLOCAR EN EL MAPA (desde el constructor, nunca a mano en la escena)
- Válvulas de vapor: 4. Galería de tuberías del Sótano, Sala de lavado del Bioterio, pasillo entre Bombas y Muelle, y Galería de la planta alta. Asigna steamParticleMaterial y el ScriptableObject.
- Sensores: 4. Galería del Bioterio, Taller de mantenimiento del Sótano, pasillos del Muelle y pasillo de la planta alta. Siempre visibles antes de activarlos y evitables agachado. Se desactivan con el Desarmador, sin gastarlo. Nunca junto al inicio, en escaleras ni pegados a un escondite.
- Que nada estorbe puertas, escaleras, escondites, objetos ni rutas de criaturas.

## PASO 5. INFORME FINAL
- Coloca NetworkIncidentReport y llama a IncidentReportHud.Draw desde ConnectionMenu.DrawEnding. No puede tapar botones en 1280x720 ni en 1920x1080. Durante la partida no se muestra ni se envía nada.

## PASO 6. VARIACIONES POR PARTIDA
- El host las decide con la misma semilla del reparto (ItemScatter.ActiveSeed), DESPUÉS de colocar los objetos, y las valida con sus posiciones reales. Si una combinación impide terminar la misión, prueba otra; si ninguna sirve, no cambia nada.
- Clientes y quien se reconecte ven lo mismo. Las puertas y rejillas elegidas deben mostrar su cadena o tornillos y bloquear también a las criaturas.
- Nunca son candidatos: las dos escaleras del Sótano, la entrada del Muelle al Bioterio, los accesos principales ni la única salida de una sala.
- Las luces fundidas son solo un cambio visual y no pueden dejar a oscuras una escalera.

## PASO 7. AMBIENTE
- Chispazos en el panel de achique cuando el agua baje del 50 %. Son locales y visuales, sin destellos rápidos, y las criaturas no los perciben.
- 3 notas con el sistema Note que ya existe, no terminales: Cuidador (Bioterio), Cuadros eléctricos (Sótano) y Dirección. Breves, contando qué falló en cada zona, con una pista general que no diga dónde está un objeto.

## NO HAGAS
Bengalas, cierres de emergencia, sobrecarga eléctrica, cooperación obligatoria, huellas húmedas, voces falsas ni objetos nuevos.

## PRUEBAS
- Regenera SOLO el laboratorio: -executeMethod SomethingWaits.DebugTools.Editor.PrototypeAssetBuilder.BuildLabOnly. Nunca BuildAll ni -BuildPrototypeAssets.
- Añade pruebas de: mensajes, válvulas y sensores alcanzables, informe solo al final, chispazos, y variaciones con 500 semillas sobre el mapa REAL.
- Pasa EditMode completo. En PlayMode usa -Filter con tus pruebas y con BasementTests, VivariumTests, DockTests, DoorSwingTests, ItemScatterSceneTests, LabMissionTests y UpperFloor. La tanda completa la pasará Claude.
- Las 3 pruebas TheBlowIsQuickButFair que fallan con AndandoYCorre ya fallaban: no las cambies.
- No digas que algo pasa si no lo has ejecutado.

## ENTREGA
- Un commit local por paso, en gemini/ideas-009. Sin push, rebase, reset, clean ni stash. No edites Docs/DECISIONS.md: apunta en el informe lo que habría que añadir.
- Informe en Docs/handoff/REPORT_ANTIGRAVITY_010.md: archivos, pruebas con números, posiciones exactas de válvulas, sensores y notas, qué no has comprobado, qué necesita dos jugadores y dudas para mí.
- Al terminar, PARA y avísame.
