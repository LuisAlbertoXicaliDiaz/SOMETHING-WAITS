# Audio y comunicación — SOMETHING WAITS

> Las reglas canónicas están en [`../GDD.md` §8](../GDD.md#8-audio-y-comunicación) y en [`../DECISIONS.md`](../DECISIONS.md) (C-01 a C-07, D-16). Este documento las desarrolla sin añadir decisiones nuevas.

## 1. Reglas aprobadas
1. **Chat de voz por proximidad** entre jugadores, disponible para todos; no exclusivo del Comunicador.
2. La **distancia y los obstáculos** podrán afectar la comunicación, según el diseño técnico posterior.
3. Los **dispositivos de comunicación** podrán ampliar o estabilizar la comunicación.
4. Las criaturas producen **sonidos propios**: pasos, respiraciones, gruñidos, golpes y sonidos ambientales.
5. Las criaturas **nunca imitan voces humanas** ni usan voces falsas para engañar a los jugadores, ni se hacen pasar por un jugador.
6. Los **pings de interfaz no** son estímulos perceptibles por las criaturas.
7. Los **sonidos físicos** de los jugadores **sí** pueden ser percibidos dentro del alcance de los sensores.
8. Las criaturas **no pueden escuchar el chat de voz** por proximidad (C-06). La propuesta contraria queda **rechazada**.
9. **Frases rápidas** como alternativa al micrófono, sin reproducir voces humanas (C-07).
10. Los **espectadores no pueden comunicarse** con jugadores vivos ni transmitir información desconocida para los supervivientes (D-16).

## 2. Canales de comunicación
| Canal | Estado |
|---|---|
| Voz por proximidad | **Hecho** con la voz de Epic (reglas en [ADR-0006](../decisions/ADR-0006-chat-de-voz-proximidad.md)); falta probarlo. Inaudible para las criaturas |
| Dispositivos (radios u otros) que amplían o estabilizan la comunicación | Aprobado como posibilidad; diseño pendiente |
| Pings de interfaz | Previsto; no perceptibles por las criaturas |
| Frases rápidas predefinidas | **Aprobado**. Diseño técnico y restricciones pendientes |
| Chat de texto libre | Sin decidir |
| Voz o mensajes de espectadores hacia los vivos | **No permitido** |

### Frases rápidas (aprobadas, diseño pendiente)
Ejemplos aprobados: «Ven aquí», «Necesito ayuda», «Encontré algo», «No hagas ruido», «Estoy perdido», «Reagrupémonos».
- No reproducen voces humanas.
- Pendiente: forma de presentación, alcance, límites de uso y si las criaturas pueden percibirlas de algún modo.

## 3. Sonido de criaturas
- Cada criatura tiene una **firma sonora inconfundible** (necesaria para identificarla y para el contrajuego).
- ElevenLabs y similares: solo para audio **pregrabado** que no sea imitación de jugadores (respiraciones, ambientes, grabaciones de la historia del mundo).

## 4. Preguntas abiertas (sin decidir)
- Diseño técnico y restricciones de las **frases rápidas**, incluido si son perceptibles por las criaturas (C-07).
- **Chat de texto libre**: ¿se incluye?
- Herramientas de comunicación del **Comunicador** (D-11).
- Comportamiento de la voz a través de dispositivos cuando hay criaturas cerca (¿interferencia por proximidad?) — solo como idea a evaluar, sin voces falsas.
