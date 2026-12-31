# SOMETHING WAITS / ALGO TE ESPERA — Game Design Document

> Versión 0.1 · 2026-12-10 · Estado: Fase 0
> Decisiones oficiales: [`DECISIONS.md`](DECISIONS.md). Si este documento y el registro difieren, **manda el registro**.
> Detalle por área: [criaturas](design/CREATURES.md) · [roles](design/ROLES.md) · [audio y comunicación](design/AUDIO_COMMUNICATION.md) · [alcance](SCOPE.md)

---

## 1. Visión
- **Tagline:** *"You taught it how to find you."*
- **Género:** terror psicológico, supervivencia y exploración cooperativa.
- **Perspectiva:** primera persona. **Plataforma inicial:** PC (Steam).
- **Jugadores:** 1–6. **Duración:** 20–40 minutos.
- **Pilar diferenciador:** criaturas que aprenden de comportamientos **observables** de los jugadores durante la partida, mediante reglas, estados, memoria y decisiones controladas. No es IA generativa.

**Principio de diseño:** una adaptación que el jugador no nota no existe. Cada estrategia adaptativa tiene señales visibles o audibles en el mundo, sin eliminar la tensión.

## 2. Bucle de partida
1. Preparación del equipo (lobby, roles, equipamiento).
2. Entrada a la instalación.
3. Exploración.
4. Cumplimiento de objetivos.
5. Eventos y amenazas.
6. Adaptación de las criaturas.
7. Recuperación de información u objetos.
8. Activación de la extracción.
9. Escape o fracaso.

Reglas de sesión:
- Solo se entra desde el lobby (sin incorporación tardía).
- Si el host se desconecta, la partida termina y todos vuelven al lobby (sin migración de host en v1.0).
- **Reconexión:** un jugador que se cae dispone de una ventana de **60 segundos** para volver; recupera su personaje, rol e inventario si el host sigue activo ([ADR-0005](decisions/ADR-0005-sin-incorporacion-tardia.md)).

## 3. Jugador: derribo, muerte y espectador
- **Derribos antes que muertes.** Un ataque de criatura derriba; los compañeros pueden reanimar. El prototipo se centra en derribo y reanimación.
- **Muerte definitiva sin reaparición** en v1.0.
- El jugador eliminado entra en **modo espectador**, con reglas de información que no favorezcan a los supervivientes:
  - Los espectadores **no pueden comunicarse** con jugadores vivos.
  - No pueden transmitir información desconocida para los supervivientes.
  - El alcance exacto de lo que puede observar un espectador está pendiente (ver §11).

## 4. Criaturas
Criaturas de v1.0: **Rastreador, Observador, Residente, Trepador, El Huésped**. Detalle en [`design/CREATURES.md`](design/CREATURES.md).

Reglas fundamentales:
1. Solo aprenden de lo que realmente han percibido.
2. No conocen posiciones ocultas de jugadores ni información interna no percibida.
3. Memoria limitada, con deterioro y niveles de confianza.
4. No se adaptan instantáneamente; número limitado de contramedidas activas.
5. Comportamientos variados; pueden equivocarse.
6. La adaptación no castiga injustamente a jugadores habilidosos.
7. **Sin memoria entre partidas** en v1.0: cada partida empieza con la memoria reiniciada.
8. La **identidad** de la criatura es **desconocida** al inicio; el Investigador puede identificarla reuniendo **dos evidencias independientes** (evidencias concretas, condiciones y herramientas pendientes).
9. **Ninguna criatura imita voces humanas** ni se hace pasar por un jugador.

Composición:
- Máximo **2 criaturas simultáneas**; **una sola** en solitario y dificultades bajas.
- **Residente + Trepador** no pueden aparecer juntas en v1.0.

## 5. Director de encuentros y dificultad dinámica
- **Capa 1:** escalado por número de jugadores (1–6): encuentros, objetivos, recursos, presión y oportunidades, no solo atributos de la criatura.
- **Capa 2:** índice de presión 0–100 con suavizado, topes de subida, fases de recuperación y momentos de calma. La caída de un jugador no aumenta la presión.
- El director **regula intensidad**; nunca transmite posiciones de jugadores a una criatura.
- Tokens: una persecución activa a la vez; emboscadas con enfriamiento global.

## 6. Roles
Sistema **híbrido**: ventajas, no exclusividad. Ningún rol es obligatorio. Detalle en [`design/ROLES.md`](design/ROLES.md). El **Comunicador** tiene aprobada su orientación (**coordinación del equipo**: repetidores, señales de emergencia, gestión de comunicaciones); sus habilidades, valores y limitaciones están pendientes.

## 7. Mapas
v1.0: **Hospital abandonado**, **Laboratorio subterráneo**, **Estación de investigación forestal**.
- Cada mapa: distribución propia, objetivos, eventos, rutas alternativas, zonas de peligro, identidad visual y sonora, condiciones de extracción.
- Variación controlada por semilla sobre mapas hechos a mano (no generación procedural).
- **Grafo de zonas** como lenguaje espacial común.
- El **greybox del laboratorio** del prototipo es la base de distribución del Laboratorio definitivo (no el mapa comercial terminado).
- En la Estación forestal, el Trepador está **limitado a interiores**.

## 8. Audio y comunicación
Reglas oficiales (detalle en [`design/AUDIO_COMMUNICATION.md`](design/AUDIO_COMMUNICATION.md)):
1. **Chat de voz por proximidad** entre jugadores, disponible para todos. No es exclusivo del Comunicador.
2. La **distancia y los obstáculos** podrán afectar la comunicación, según el diseño técnico posterior.
3. Los **dispositivos de comunicación** podrán ampliar o estabilizar la comunicación.
4. Las criaturas pueden producir **sonidos propios**: pasos, respiraciones, gruñidos, golpes y sonidos ambientales.
5. Las criaturas **nunca imitan voces humanas** ni utilizan voces falsas para engañar a los jugadores.
6. Los **pings de interfaz no** son estímulos perceptibles por las criaturas.
7. Los **sonidos físicos** producidos por los jugadores **sí** pueden ser percibidos si están dentro del alcance de los sensores de la criatura.
8. Las criaturas **no pueden escuchar el chat de voz** por proximidad.
9. **Frases rápidas** predefinidas como alternativa al micrófono (p. ej. «Ven aquí», «Necesito ayuda», «Encontré algo», «No hagas ruido», «Estoy perdido», «Reagrupémonos»). No reproducen voces humanas. Diseño técnico y restricciones pendientes.
10. Los **espectadores** no pueden comunicarse con jugadores vivos.

## 9. Rejugabilidad
Selección de criaturas, combinaciones controladas, objetivos variables, eventos aleatorios, variantes de escenario, extracciones distintas, adaptación de las criaturas y dificultad dinámica. Composición mediante el **Run Composer** (determinista con semilla, en el host).

## 10. Alcance
Ver [`SCOPE.md`](SCOPE.md).

## 11. Pendiente de definir
- **Comunicador** (D-11): habilidades definitivas, valores y limitaciones.
- **Espectadores** (D-16): alcance exacto de observación.
- **Investigador** (D-17): evidencias definitivas, condiciones de aparición y herramientas.
- **Reconexión** (T-21): hecha; falta probarla con dos equipos y el visto bueno a sus detalles.
- **Frases rápidas** (C-07): hechas; falta el visto bueno a sus límites.
