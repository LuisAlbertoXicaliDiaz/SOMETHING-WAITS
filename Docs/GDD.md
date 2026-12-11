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

Reglas de sesión: solo se entra desde el lobby (sin incorporación tardía). Si el host se desconecta, la partida termina y todos vuelven al lobby.

## 3. Jugador: derribo, muerte y espectador
- **Derribos antes que muertes.** Un ataque de criatura derriba; los compañeros pueden reanimar. El prototipo se centra en derribo y reanimación.
- **Muerte definitiva sin reaparición** en v1.0.
- El jugador eliminado entra en **modo espectador**, con reglas de información que no favorezcan a los supervivientes (detalle pendiente, ver §11).

## 4. Criaturas
Criaturas de v1.0: **Rastreador, Observador, Residente, Trepador**. Detalle en [`design/CREATURES.md`](design/CREATURES.md).

Reglas fundamentales:
1. Solo aprenden de lo que realmente han percibido.
2. No conocen posiciones ocultas de jugadores ni información interna no percibida.
3. Memoria limitada, con deterioro y niveles de confianza.
4. No se adaptan instantáneamente; número limitado de contramedidas activas.
5. Comportamientos variados; pueden equivocarse.
6. La adaptación no castiga injustamente a jugadores habilidosos.
7. **Sin memoria entre partidas** en v1.0: cada partida empieza con la memoria reiniciada.
8. La **identidad** de la criatura es **desconocida** al inicio; el Investigador puede identificarla reuniendo evidencias.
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
Sistema **híbrido**: ventajas, no exclusividad. Ningún rol es obligatorio. Detalle en [`design/ROLES.md`](design/ROLES.md). El diseño del **Comunicador está pendiente**.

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

## 9. Rejugabilidad
Selección de criaturas, combinaciones controladas, objetivos variables, eventos aleatorios, variantes de escenario, extracciones distintas, adaptación de las criaturas y dificultad dinámica. Composición mediante el **Run Composer** (determinista con semilla, en el host).

## 10. Alcance
Ver [`SCOPE.md`](SCOPE.md).

## 11. Pendiente de definir
- Diseño definitivo del **Comunicador** (D-11).
- Reglas de información y de voz del **modo espectador**.
- Si la **voz de proximidad** de los jugadores es un estímulo audible para las criaturas.
- Proveedor técnico del chat de voz.
- Reconexión de un jugador que se cae durante la partida.
