# Salas con código — plan de construcción

**Objetivo:** crear y unirse a una partida con un código de seis signos, por Epic, sin IP ni puerto a la vista.
**Encargo:** pedido del usuario del 2026-12-26 y pantallas aprobadas («va si me gusto solo ponle una animacion al cassete con movimiento»), en `BuildLogs/SalasEpic/`.
**Ejecución:** Claude, en la sesión; una revisión al final. Sin commit ni push hasta que el usuario lo diga. No se mezcla con Dogdi.

## Normas
- Las claves (`Assets/StreamingAssets/EOS`) se ignoran en git **antes** de copiarlas; se comprueba con `git check-ignore`. Nunca se muestran.
- Sin claves, sin internet o sin Epic el juego abre y se juega solo.
- Máximo 6. No se entra con la partida empezada (ADR-0005). Si el anfitrión se va, todos al menú (ADR-0004).
- La IP queda por dentro para pruebas y jugadores virtuales: `StartHost(port)` y `StartClient(address, port)` no cambian.
- `C:\Proyectos\PRUEBA-EPIC` es de solo lectura.

## Piezas
| Archivo | Qué hace |
|---|---|
| `Packages/com.playeveryware.eos/` | Paquete 6.3.2 recortado a Windows x64 (297 → ~40 MB; el original pasa del límite de GitHub) |
| `Networking/Rooms/RoomCode.cs`, `Fragments.cs`, `EpicTransport.cs` | Traídos de la prueba, espacio `SomethingWaits.Net` |
| `Networking/Rooms/IRooms.cs` | `SignIn`, `Create`, `Join`, `Leave`, `Code`; así las pruebas usan una sala fingida |
| `Networking/Rooms/EpicRooms.cs` | La de verdad; crea `EOSManager` la primera vez que hace falta |
| `Networking/Rooms/RoomFlow.cs` | Estados: `Idle, Creating, Searching, Entering, Open, Failed`; `Failure` con aviso y qué hacer; cancelar; un solo intento a la vez |
| `Networking/Session/SessionService.cs` | Versión en los datos de conexión; elegir transporte; cerrar la sala al salir |
| `UI/Prototype/CassetteHud.cs` | Casete: código, casillas, sello de error, carretes girando y entrada |
| `UI/Prototype/JoinRoomHud.cs` | Pantalla «Unirse» |
| `HostSetupHud`, `LobbyHud`, `ConnectionMenu` | Fuera IP y puerto; «Crear sala», «Jugar solo», código y «Copiar código» |

## Pasos (cada uno: prueba que falla → código → prueba que pasa)
1. **Paquete y claves.** `.gitignore`, copia recortada, compila en editor y en EditMode.
2. **Código y trozos.** Pruebas de `RoomTests` traídas: signos, minúsculas, guiones, seis exactos, dos jugadores sin mezclarse.
3. **Entrada por versión y avisos.** `ConnectionRules.Evaluate(..., version)`; `ReasonVersion`; los avisos en inglés de Netcode no llegan al jugador.
4. **`RoomFlow` con sala fingida.** Crear dos veces seguidas crea una; cancelar al buscar no entra después; cada fallo tiene aviso y arreglo; salir deja crear otra.
5. **Sesión por sala.** PlayMode con sala fingida sobre conexión local: crear, código visible, unirse, salir, volver a crear.
6. **Casete y «Unirse».** Seis casillas que avanzan solas; pegar entero; borrar; signo no válido no entra; «Entrar» solo con seis; con mando, arriba y abajo cambian el signo.
7. **Crear y sala de espera.** Sin IP ni puerto en ningún texto (prueba que los busca en `UI/`); «Copiar código» → «Copiado»; n de 6.
8. **Capturas** de las tres pantallas y de los errores a 1280x720, 1920x1080 y 21:9, miradas una a una.
9. **Epic de verdad:** dos procesos en este PC con identidades distintas. Dos redes y seis personas: las prueba el usuario.
10. `DECISIONS.md`, ADR nuevo, revisión final y lista de qué probar.

## Casos que hay que cuidar
- Pulsar «Crear sala» dos veces, o cancelar justo cuando responde Epic.
- El mapa elegido no es el cargado: la sala se crea **después** de cargar la escena.
- La partida empieza mientras alguien está entrando.
- Cerrar el juego con la sala abierta: no debe quedar una sala fantasma con ese código.
- Portapapeles con espacios, guiones, saltos de línea o un texto largo.
