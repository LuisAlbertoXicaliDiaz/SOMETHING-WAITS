# ADR-0010 — Salas con código por Epic Online Services

- **Estado:** Aceptada por el usuario (servicio y pantallas). Lo marcado con [C] lo propuso Claude y está **sin confirmar**.
- **Fecha:** 2026-12-26

## Contexto
Para jugar entre casas había que dar la IP y abrir puertos. El usuario quiere entrar con un código y sin pagar nada: por eso descartó Unity Relay.

## Decisión
- Quien crea la sala recibe un código de **seis signos**, sin `0 O 1 I L`, para leerlo en voz alta. Los demás lo escriben o lo pegan. **El jugador ya no ve ni usa IP ni puerto.**
- El servicio es **Epic Online Services**: gratis y sin cuenta de Epic (identidad del equipo). Paquete oficial `com.playeveryware.eos` 6.3.2.
- Transporte propio (`EpicTransport`) y no el de ejemplo de Epic, que mezcla los trozos de varios jugadores.
- [C] **IP siempre ocultas:** todo pasa por los servidores de Epic. Medido por el usuario entre dos redes: 90-100 ms, frente a 68-72 ms en directo.
- Siguen igual: el host manda (ADR-0003), si se va termina la partida (ADR-0004), nadie entra con la partida empezada (ADR-0005) y el máximo es de seis. El host rechaza además otra versión del juego.
- La conexión directa queda **solo por dentro**: pruebas, jugadores virtuales y «Jugar solo», que solo escucha en el propio equipo.
- Sin internet, sin Epic o sin claves, el juego abre igual. Al fallar la sala se ofrece reintentar o jugar solo.

## Piezas
| Archivo | Qué hace |
|---|---|
| `Networking/Rooms/RoomCode`, `CodeEntry` | El código y las seis casillas |
| `Networking/Rooms/RoomFlow` | Los pasos, un intento a la vez, la espera máxima (20 s) y los avisos |
| `Networking/Rooms/IRooms`, `EpicRooms` | El servicio; en las pruebas se cambia por una sala fingida |
| `Networking/Rooms/EpicTransport`, `Fragments` | La conexión entre jugadores |
| `UI/Prototype/CassetteHud`, `JoinRoomHud` | El casete y la pantalla de unirse |

## Claves y paquete
- Las claves están en `Assets/StreamingAssets/EOS`, **ignorado por git**. Sin esa carpeta no hay salas; el `.exe` la lleva dentro.
- El paquete original pesa 127 MB y GitHub no admite archivos de más de 100. Va **recortado a Windows de 64 bits** en `Packages/com.playeveryware.eos` (27 MB; se conserva el código de las demás plataformas porque el común lo nombra, sin sus bibliotecas). Para otra plataforma o versión hay que recortarlo de nuevo.

## Consecuencias
- Hace falta internet para jugar con otros, también dentro de la misma casa.
- Dos copias en el mismo PC comparten identidad y Epic no las deja verse: la segunda se abre con `-otro`. Los jugadores virtuales de Unity estrenan identidad solos.
- **Límite de dos copias en un PC:** la segunda sustituye la identidad guardada. Epic renueva el permiso a los 59 minutos; la primera copia renueva entonces con la identidad de la otra y se cae a la hora. Entre PC distintos no ocurre. Durante una partida de verdad no hay que abrir `-otro` ni jugadores virtuales en ese PC.
- El PC necesita Visual C++ de Microsoft, que casi todos traen. Aprobado por el usuario el 2026-12-26: el instalador oficial (`Redist/VC_redist.x64.exe`, 14.44.35211, descargado de `aka.ms/vs/17/release/vc_redist.x64.exe`, firma de Microsoft válida) se copia junto al `.exe` al compilar, y si las salas no arrancan el juego dice que se instale.
- Reconexión de 60 s (T-21): implementada en local, sin probar con dos equipos ([ADR-0005](ADR-0005-sin-incorporacion-tardia.md)).
