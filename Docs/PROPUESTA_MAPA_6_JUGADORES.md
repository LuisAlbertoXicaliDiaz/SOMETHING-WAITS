# Propuesta: ampliar el laboratorio para 6 jugadores

**Estado:** **aprobada** por el usuario el 2026-12-17 (D-19), con un cambio: **todo el mapa está abierto siempre**, también en solitario. La sección 4 queda sustituida.

## 1. Situación actual

- El laboratorio ocupa unos **3.300 m²** sumando las dos plantas: zonas A–G, alas H–K, taller, subestación y planta superior. Las medidas salen de las losas de `PrototypeAssetBuilder.*.cs`.
- Su huella es de unos 50 × 58 m.
- Con 6 jugadores tocan unos 550 m² por persona. El grupo acaba en los mismos pasillos, las criaturas siempre tienen a alguien cerca y los objetivos se agotan en pocos minutos.

## 2. Objetivo

- Para 5–6 jugadores, unos **8.000–8.500 m²**, es decir, 2,5 veces lo actual. No conviene más: el mapa se sentiría vacío y las partidas se alargarían.
- ~~El mapa crece con el grupo~~ (sustituido: todo abierto siempre, ver §4).
- Cada ala tiene un juego propio, no solo más pasillos.

Encaja con las decisiones aprobadas:
- **D-15**: el greybox es la base del mapa definitivo. Se amplía, no se sustituye.
- **K-02**: el Hospital será otro mapa, por eso no hay ala de enfermería.
- **K-04**: la dificultad depende del número de jugadores.

## 3. Las tres alas nuevas

Cada ala se conecta con el laboratorio por **dos sitios**, para que siempre haya un camino de vuelta y nunca sea un callejón sin salida.

### Ala N · Bioterio (norte, ~1.500 m²)
- **Qué es:** donde se criaban los animales de prueba. Pasillos de jaulas, corrales, cámara frigorífica, quirófano veterinario y sala de lavado.
- **Entradas:** desde Criogenia y desde el Invernadero.
- **Juego propio:**
  - Muchas jaulas y corrales, así que hay escondites a cada paso.
  - Puertas de jaula que hacen ruido al abrirse.
  - Cebo para atraer criaturas.
- **Criatura que encaja:** el Cabrío, porque es su sitio de origen.

### Ala E · Muelle de carga (este, ~1.800 m²)
- **Qué es:** una nave grande con estanterías altas en filas que forman un laberinto. También tiene un andén de camiones, una oficina de envíos y una grúa puente.
- **Entradas:** desde el Archivo y desde el Taller.
- **Juego propio:**
  - Es la única zona amplia del mapa: se ve lejos con la linterna, pero también te ven a ti.
  - Hay claraboyas con algo de luz de luna.
  - Las estanterías tapan la vista y dejan rodear a una criatura.
- **Criatura que encaja:** el Rastreador, que persigue por espacios abiertos.

### Ala S · Sótano inundado (planta −1, ~1.800 m²)
- **Qué es:** el nivel de mantenimiento bajo el laboratorio: depósitos, bombas de achique, tuberías y cuadros eléctricos. Parte del suelo está con agua hasta los tobillos.
- **Entradas:** escaleras desde la Sala de bombas y una escotilla desde Dormitorios.
- **Juego propio:**
  - El agua hace ruido al andar: correr salpica y lo oyen las criaturas. Usa el sistema de ruido que ya existe.
  - Se puede vaciar el agua con las bombas, a cambio de hacer mucho ruido.
  - Es oscuro y con techos bajos.
- **Criatura que encaja:** el Trepador, que va por las tuberías del techo.

## 4. Todo abierto siempre

**Cambio del usuario (2026-12-17):** el mapa entero es accesible con cualquier número de jugadores, también con uno solo. No se cierran alas según el tamaño del grupo. La dificultad por número de jugadores (K-04) se ajusta por otras vías, no con el tamaño del mapa.

## 5. Objetivos que obligan a separarse

- Los objetivos de la misión se reparten entre el laboratorio y las alas, en sitios distintos en cada partida, para que haya que recorrer el mapa y, en grupo, separarse.
- **Propuesta opcional:** un objetivo para dos personas, por ejemplo dos palancas en alas distintas que hay que bajar a la vez. Obliga a coordinarse a distancia: habría que ver si basta con el chat de voz por proximidad o hace falta algo para hablar de lejos.

## 6. Criaturas

- Cada criatura tiene preferencia por un ala, pero no está encerrada en ella.
- Hay que decidir si con 5–6 jugadores sale una criatura más. Esto es para aprobar, no está decidido.

## 7. Rendimiento en PCs modestos

- Cada ala va en su propio objeto raíz. Si no hay ningún jugador dentro ni cerca, se apagan sus luces y no se dibuja. Falta comprobar cómo lo resuelve hoy el laboratorio, para seguir la misma técnica.
- Las puertas entre alas tapan la vista, así que nunca se dibujan dos alas enteras a la vez.
- Las pruebas de rendimiento actuales deben seguir pasando con todo abierto.

## 8. Fases y tiempos aproximados

1. **Fase 1:**
   - El **Muelle de carga**, que es el más sencillo porque está en la misma planta y es diáfano.
   - Pruebas automáticas y una partida tuya con varios jugadores.
   - Unas **2–3 sesiones de trabajo**.
2. **Fase 2:** el **Bioterio**, unas 2 sesiones.
3. **Fase 3:** el **Sótano inundado**, con el agua y su ruido, y las bombas de achique. Unas 2–3 sesiones.

Después de cada fase pruebas tú. No se pasa a la siguiente sin tu visto bueno.

## 9. Aprobado (2026-12-17)

- [x] Las tres alas y sus temas.
- [x] Todo abierto siempre (sustituye la tabla por jugadores).
- [x] Objetivos repartidos por el mapa.
- [x] Empezar por el Muelle de carga.
- [ ] Pendiente: una criatura más con 5–6 jugadores. La palanca para dos personas también queda pendiente.
