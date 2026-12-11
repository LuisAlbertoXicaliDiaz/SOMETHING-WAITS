# ADR-0006 — Chat de voz por proximidad

- **Estado:** Aceptada en diseño · **proveedor técnico pendiente**
- **Fecha:** 2026-12-10
- **Sustituye a:** la propuesta anterior "sin chat de voz integrado; solo pings y texto".

## Decisión (aprobada)
- El juego **tendrá chat de voz por proximidad**, disponible para **todos** los jugadores.
- El chat de voz **no** es exclusivo del Comunicador.
- La distancia y los obstáculos podrán afectar la comunicación (detalle en diseño técnico posterior).
- Los dispositivos de comunicación podrán ampliar o estabilizar la comunicación.
- **Ninguna criatura** imita voces humanas, reproduce voces falsas de compañeros ni se hace pasar por un jugador.
- Los pings de interfaz no son estímulos perceptibles por las criaturas.
- **Actualización 2026-12-10 (handoff 002):** las criaturas **no pueden escuchar** el chat de voz (C-06; propuesta contraria rechazada).
- **Actualización 2026-12-10 (handoff 002):** los espectadores **no pueden comunicarse** con jugadores vivos (D-16).

## Pendiente
- **Proveedor:** Vivox (Unity), Steam Voice, Dissonance (asset de pago) u otro. Criterios: espacialización/oclusión, soporte de canales de radio, coste, integración con NGO y Steam, y capacidad de separar el canal de espectadores del de los vivos.

## Consecuencias
- La voz se integra como módulo aislado (`SomethingWaits.Voice` o dentro de `SomethingWaits.Net`), sin que la lógica de criaturas dependa de ella.
- El audio de voz **nunca** se conecta al sistema de percepción de las criaturas.
- Los espectadores no pueden emitir voz hacia los jugadores vivos.
