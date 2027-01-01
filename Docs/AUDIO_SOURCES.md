# Procedencia de los sonidos grabados

Los sonidos de `Assets/_Project/Resources/Audio/` se crean con `Tools/audio/make_creature_sounds.py` a partir de grabaciones que aportó el usuario el 2026-12-12 (carpeta `Descargas/Sonidos`). **Los originales no están en el repositorio.** El resto del audio del juego se genera por código.

| Origen | Se usa en | Permiso conocido |
|---|---|---|
| *Jumpscare Sound Effects (Free Download)* — 99Sounds | Golpes de los tres gritos, de las capturas y de la música | **Licencia leída el 2026-12-12** (<https://99sounds.org/license/>): uso personal y comercial, también en juegos, con modificaciones y sin citar. **Prohíbe** vender o repartir los archivos sueltos. Falta: el archivo es un MP3 que no parece la descarga oficial; conviene bajar el paquete de su web y guardar la prueba |
| *Sonido Ambiente Terror … SIN COPYRIGHT* — FreeSoundEffects | `ambiente_fondo` | El título dice «sin copyright». **Sin confirmar:** no se ha encontrado una licencia escrita (buscado el 2026-12-12) |
| *Sonido Aterrador … SIN COPYRIGHT* — FreeSoundEffects | `ambiente_tension` | Igual. **Sin confirmar** |
| *SONIDOS DE TERROR 8D* (cuatro recopilaciones) — sonidosKMD | Gritos, rugidos, risas y sonidos lejanos | **Sin confirmar:** no se conoce ninguno ni se ha encontrado. Parecen recopilaciones de terceros |

**Estado: NO listo para distribuir.** Casi todos los sonidos finales mezclan varias fuentes, así que basta una sin confirmar para bloquearlos.

**Antes de publicar el juego, o de hacer público el repositorio con estos archivos,** hay que confirmar los permisos o sustituir las capas. Transformar un sonido no quita los derechos del original. Para sustituirlas basta con cambiar los cortes del principio del script y volver a ejecutarlo: los nombres no cambian.

Sustituto seguro: grabaciones propias (gritos, gruñidos, risas y golpes con el móvil, en una habitación con ropa o mantas, a un palmo y sin saturar) o bibliotecas con licencia explícita para juegos.

## Archivos de captura (2026-12-12)

`<criatura>_captura_golpe.wav` y `<criatura>_captura_grito.wav` salen de `_golpe` y `_grito` con más distorsión y volumen. Tienen **el mismo origen y los mismos permisos pendientes**. Se regeneran solos con el tercer argumento del script: `captura`.

Los `_golpe` y `_grito` anteriores ya no suenan en el juego, pero siguen en el repositorio: son la entrada del script y no se borran sin acordarlo.

## Trepador, Residente y Cabrío (2026-12-13)

- `trepador_*` y `residente_*` mezclan las mismas fuentes: **mismos permisos pendientes**.
- `cabrio_balido` y `cabrio_aviso` son sintéticos, sin grabaciones: no tienen permisos de terceros.
- `cabrio_captura_golpe` usa síntesis y 99Sounds. `cabrio_captura_grito` añade una capa de sonidosKMD: **sin confirmar**.

## Grabaciones con licencia libre (2026-12-14)

Descargadas por Antigravity; licencias anotadas en `C:\Users\Luiyi0\Downloads\Sonidos\Licenciados\LICENCIAS.md` (sin comprobar una por una por Claude). Las CC-BY obligan a citar al autor: están en el juego, en Opciones → Créditos (`GameCredits.cs`).

| Archivo en el juego | Origen | Autor | Licencia |
|---|---|---|---|
| `pisada_cristal_1..3` | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | rubberduck | CC0 1.0 |
| `pisada_agua_1..4` | https://opengameart.org/content/footsteps-on-different-surfaces | congusbongus | **CC-BY 3.0** |
| `lata_1`, `lata_2` | https://opengameart.org/content/27-metal-audio-samples-sfx | blacklodgegames | CC0 1.0 |
| `lata_3`, `lata_4` | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | rubberduck | CC0 1.0 |

## Cabrío con grabaciones reales (2026-12-15)

Fuente: BigSoundBank (Joseph Sardin), **CC0 / dominio público**; no exige créditos. Originales en `Downloads\Sonidos`.
Se procesan con `Tools/audio/cabrio_audio.py` (más graves y lentos, octava fantasma, garganta rasgada y eco de pasillo):

| Archivo del juego | Original |
|---|---|
| `cabrio_balido_1`, `cabrio_balido_2`, `cabrio_aviso_grabado` | Goat #1 (id 1380) |
| `cabrio_balido_3`, `cabrio_balido_4` | Goat #2 (id 1381) |
| `cabrio_balido_5`, `cabrio_balido_6` | Bleating Goat #1 (id 279) |
| `cabrio_balido_7`, `cabrio_balido_8` | Bleating goat #2 (id 280) |
| `cabrio_resoplido_1`, `cabrio_resoplido_2` | Breath of a horse #2, Breath horse #3 (ids 286, 287) |
| `cabrio_embestida_1`, `cabrio_embestida_2` | Punch #5, Punch #6 (ids 2460, 2461) |
| `cabrio_golpe_puerta` | Plant a wooden picket (id 1389), el golpe más fuerte |

## Criatura aturdida por un dardo (2026-12-15)

Generados con código (`Tools/audio/make_stun_sounds.py`, numpy), sin grabaciones ni licencias de terceros:
`aturdido_quejido_1`, `aturdido_quejido_2` (quejido grave, ronco, con eco) y `aturdido_respiracion` (respiración pesada en bucle).
Cada criatura los toca con su propio tono (`CreatureBodyPose`): más grave el Residente y el Cabrío, más agudo el Trepador.
Si faltan los archivos, la criatura se aturde igual, sin sonido.

## Mono de cuerda con platillos (2026-12-15)

Generados con código (`Tools/audio/make_decoy_sounds.py`, numpy), sin grabaciones ni licencias de terceros:
`mono_cuerda` (clic-clic de trinquete al dar cuerda), `mono_platillos_1` y `mono_platillos_2` (choque de platillos pequeños de lata,
se alternan) y `mono_engranaje` (engranajes en bucle mientras toca). El juego no tiene mezclador de audio: suenan con fuentes 3D
normales, como el resto de efectos. Si faltan los archivos, el mono funciona igual (y las criaturas lo oyen), sin sonido.


## Bengala, jeringa de adrenalina y cuña para puertas (2026-12-22)

Generados íntegramente por código en `ProceduralSounds.cs`, sin grabaciones ni licencias de terceros:
- `flare_ignite`: raspado inicial y chispazo al encender la bengala.
- `flare_burn`: chisporroteo constante en bucle (1,5 s) mientras arde la bengala.
- `syringe_use`: clic mecánico breve y soplo presurizado al aplicar la jeringa de adrenalina.
- `wedge_place`: roce corto y golpe sordo al encajar una cuña bajo la puerta.
- `wedge_break`: chasquido seco cuando una criatura fuerza una puerta con cuña y la rompe.

## Vial de muestra y escáner de Dirección (2026-12-22)

Generados íntegramente por código en `ProceduralSounds.cs`, sin grabaciones ni licencias de terceros:
- `vial_clink`: doble tintineo de cristal agudo cuando la muestra en mano se agita cerca de una criatura (no produce estímulos para las criaturas).

Escáner de Dirección: creados por `Tools/audio/make_scanner_sounds.py` (numpy), sin grabaciones ni licencias de terceros:
- `escaner_arranque.wav`: al colocar el vial. Rehecho el 2026-12-31 a petición del usuario («muy feo y genérico»): el cristal roza la guía y asienta con su líquido, la tapa cierra en dos tiempos, la junta traga aire y el rotor arranca con esfuerzo.
- `escaner_centrifuga.wav`: bucle de 4 s. Rotor pesado y descompensado dentro de un mueble de chapa, rodamientos picados, el vial suelto en su soporte y dos golpes blandos desde dentro. Sube de tono al avanzar el análisis.
- `escaner_chirrido.wav`: cada 2,5 s el rodamiento se agarra: tirones de acero, gemido de chapa y golpes. Es el ruido que atrae a las criaturas.
- `escaner_fin.wav`: el rotor se para con el freno rozando (al final se oye cada vuelta), salta el cierre, escapa el aire y suena una campanilla vieja.
- Los tres últimos, rehechos también el 2026-12-31 («cambia el sonido que emite esta cosa»): sonaban a zumbido electrónico.

## Lanzadardos (2026-12-23)

Generados con `Tools/audio/make_dart_sounds.py`, sin grabaciones. Sustituyen a las de EmoPreben (CC0) y dklon (CC-BY 3.0), que ya no se usan: la del impacto duraba 18 s casi en silencio.

- `dardo_disparo.wav`: gatillo, válvula y golpe de aire comprimido.
- `dardo_impacto.wav`: en una criatura o un jugador, pinchazo y golpe sordo.
- `dardo_pared.wav`: en pared, suelo u objeto, chasquido y rebotes.

## Bombas de achique del sótano (2026-12-23)

Generadas con `Tools/audio/make_pump_sounds.py`, sin grabaciones. Sustituyen al zumbido de 52 Hz, que en altavoces normales casi no se oía.

- `achique_arranque.wav`: relé, dos intentos y coge velocidad.
- `achique_marcha.wav`: bucle de 8 s con pistones, válvulas, carcasa suelta, engranajes y agua a golpes.
- `achique_parada.wav`: pierde fuerza, traga aire y se para con un golpe.

## Sujeto que despierta en un tubo (2026-12-23)

`tubo_grito`: alarido agudo generado con código (`Tools/audio/make_tank_scream.py`, numpy), sin grabaciones ni licencias de terceros.

## Sirena de comida y compuerta (2026-12-24)

Generados con código (numpy), sin grabaciones ni licencias de terceros.

- `comedero_sirena`: sirena mecánica de tres llamadas con pienso cayendo (`Tools/audio/make_feed_siren.py`).
- `comedero_comer`: bucle de mordiscos, crujidos y gruñido (`Tools/audio/make_feed_siren.py`).
- `compuerta_suelta`: golpe de hierro, volante y aire (`Tools/audio/make_hatch_sound.py`).

## Mapa del bosque (2026-12-24)

Generados con código (`Tools/audio/make_forest_sounds.py`, numpy), sin grabaciones ni licencias de terceros.

- `bosque_viento`: bucle de 24 s con viento, agujas de pino, cables de la antena y algún grillo.
- `bosque_rama_1` a `bosque_rama_3`: chasquidos lejanos con eco. No son pistas ni estímulos.
- `bosque_hoguera` (bucle de 14 s) y `bosque_hoguera_plano` (4,6 s, para la cinemática): soplo, siseo y chasquidos de la leña. No es un estímulo.
- `bosque_paso_1` a `bosque_paso_6`: pasos sobre hojarasca, solo al aire libre.
- `bosque_lluvia` (bucle de 17 s): manto de lluvia, gotas en las agujas y goterones en la hojarasca. Bajo techo se oye apagada. No es un estímulo.

## El Carnicero, criatura del bosque (2026-12-24)

La **voz** sale de grabaciones de cerdos reales (`Tools/audio/cerdo_audio.py`): gruñidos, resoplidos, chillidos, olfateo, resuello, hozar, llamadas a lo lejos, golpe y captura. Se bajan de tono, se superponen y se ensucian. Los **pasos y la cadena** son síntesis (`Tools/audio/make_swine_sounds.py`). Son de animal: no imitan voces.

Grabaciones de Freesound, todas **CC0 1.0** (dominio público, no exige citar). Descargadas el 2026-12-24 con permiso del usuario, como vista previa en OGG de alta calidad; los originales están en `Descargas/Sonidos/Cerdo`, fuera del repositorio.

| Autor | Números en freesound.org | Licencia comprobada |
|---|---|---|
| JarredGibb (paquete «Animal Farm») | 233110, 233111, 233114–233119, 233147–233149, 233152–233156, 233163, 233164, 233168–233171, 233178–233187 | En la página de 233110, 233147, 233155 y 233185; el resto, por el filtro CC0 de la búsqueda |
| Jofae | 352698 | En su página |
| mrmunk | 344972 | En su página |
| Mastersoundboy2005 | 770339 | En su página |
| BBlackERs | 579553 | En su página |
| TheKingOfGeeks360 | 839526 | En su página |
| TheGreenEyedGhost | 707788 | En su página |
| goataamericannovel | 725919 | En su página |

## Generadores y huida del bosque (2026-12-26)

Los generadores y el timbre son síntesis propia (`Tools/audio/make_engine_sounds.py`). El motor de la camioneta sale de dos grabaciones reales (`Tools/audio/make_truck_sounds.py`).

| Grabación | Página | Autor | Licencia | Uso |
|---|---|---|---|---|
| Car: Difficult Start (0872) | https://bigsoundbank.com | Joseph Sardin | CC0 | Arranque fallido y motor |
| Car on a Road (1286) | https://bigsoundbank.com | Joseph Sardin | CC0 | Ruido de rodar |

Descargadas el 2026-12-26 con permiso del usuario; los WAV originales están fuera del repositorio, en `Descargas\Sonidos\Carro`. Para rehacer los clips: `python -I Tools/audio/make_truck_sounds.py <carpeta de los originales>`.

- `generador_arranque` (6,2 s) y `generador_marcha` (bucle de 6 s): el motor de los generadores. Su ruido **sí es un estímulo** para las criaturas mientras está reciente.
- `barrera_timbre` (bucle de 2 s): el timbre de la barrera mientras se levanta.
- El sonido de las dos cintas VHS (música de bienvenida, zumbido y golpes) lo sintetiza y mezcla `Tools/make-vhs-tapes.py` con sonidos que ya estaban en el juego. No es un estímulo para las criaturas.
- La camioneta, con el motor grabado: se corta en trozos cortos, se ordenan por revoluciones y se vuelven a montar al ritmo de la huida, un poco más graves que el coche original:
  - `camioneta_huida` (15 s): el motor de la cinemática final de un tirón, del arranque a perderse de vista. **Va a la medida de `ForestEscapeFilm`**: si cambian los tiempos de la película, hay que cambiar los del generador.
  - `camioneta_intento` (también al cerrarse la salida del bosque), `camioneta_marcha` (bucle), `camioneta_golpe` y `camioneta_derrape` (estos dos, síntesis). `camioneta_ralenti` (bucle) no se usa todavía.

## Dogdi, The Hound (2026-12-26)

La voz sale de grabaciones reales (`Tools/audio/hound_audio.py`): el perro manda; debajo va la misma voz una octava más grave y un felino que le da pecho, y todo se rasga y suena en un sótano. Es de animal: no imita a una persona.

Grabaciones de Freesound, todas **CC0 1.0**, comprobado en la página de cada una. Descargadas el 2026-12-26 con permiso del usuario, como vista previa en OGG de alta calidad; los originales están en `Descargas/Sonidos/Dogdi`, fuera del repositorio.

| Archivo | Número en freesound.org | Autor | Uso |
|---|---|---|---|
| `atacando` | 479633 | craigsmith | Rugidos, salto, mordisco y captura |
| `furioso` | 439535 | CmdRobot | Rugidos y captura |
| `grande` | 619045 | mrrap4food | Ladridos |
| `grunidos` | 122183 | qubodup | Gruñidos de aviso |
| `ataque` | 461516 | 15GPanskaBokstefflova_Nicola | Quejidos y captura |
| `grave` | 829986 | randbsoundbites | Fondo de los gruñidos |
| `husky` | 115357 | simcotter | Aullidos y captura |
| `lobo` | 500646 | betchkal | Aullidos |
| `manada` | 158780 | Paresh | Los que contestan en el aullido lejano |
| `jadeo` | 321127 | hargissssound | Jadeo |
| `unas` | 199919 | sittingmonkeyanim | Uñas y pasos |
| `tigre` | 263115 | lauramellis | Captura |
| `leon` | 69570 | Bidone | El pecho de casi todos |

- `perro_ataque_1–4`: dos ladridos (0,17 y 0,36 s) y el rugido del salto (0,66 s), a la medida del gesto. `perro_mordisco_1–3`: los dientes cierran a los 0,42 s; `perro_dentellada_1–3` es lo mismo ya encima.
- `perro_ladrido_1–6`, `perro_rugido_1–6`, `perro_grunido_1–5`, `perro_quejido_1–3`, `perro_aullido_1–4` (de cerca), `perro_lejos_1–4` (por el edificio), `perro_unas_1–5`, `perro_paso_1–5`, `perro_jadeo` (bucle), `perro_captura_golpe` y `perro_captura_grito`.
- Para rehacerlos: `python -I Tools/audio/hound_audio.py <carpeta de los originales> Assets/_Project/Resources/Audio`.

## Válvula de achique y ascensor con grabaciones reales (2026-12-27)

Fuente: BigSoundBank (Joseph Sardin), **CC0 / dominio público** (licencia leída en cada ficha el 2026-12-27); no exige créditos. Originales en `Downloads\Sonidos\BigSoundBank_valvula_ascensor`.
Se montan con `Tools/audio/make_water_elevator_sounds.py`; el chirrido, los golpes de hierro y la campana son sintéticos. Sustituyen a los de `make_pump_sounds.py`.

| Archivo del juego | Original |
|---|---|
| `achique_arranque`, `achique_marcha`, `achique_parada` | [Electric pump + water (id 710)](https://bigsoundbank.com/electric-pump-water-s0710.html) y [Water flowing down a sewer #3 (id 2439)](https://bigsoundbank.com/water-flowing-down-a-sewer-3-s2439.html) |
| `ascensor_llega`, `ascensor_sube`, `ascensor_puertas` | [Elevator, 6 floors (id 1712)](https://bigsoundbank.com/elevator-6-floors-s1712.html) |
| `ascensor_campana` | Sintético |

## Menús (2026-12-28)

Fuente: BigSoundBank (Joseph Sardin), **CC0 / dominio público** (licencia leída en cada ficha el 2026-12-28); no exige créditos. Originales en `Downloads\Sonidos\BigSoundBank_menu`.
Se recortan con `Tools/audio/make_menu_sounds.py`. Cuándo suena cada uno y su volumen, en `UiSounds.cs`; van con el volumen de Efectos.
La primera versión, sintética, se descartó: al usuario le sonaba a eructos (tenía un golpe grave que bajaba de tono).

| Archivo del juego | Original |
|---|---|
| `menu_mover_1–3` (pasar de opción), `menu_valor` (cambiar un ajuste) | [Typewriter #2 (id 2835)](https://bigsoundbank.com/typewriter-2-s2835.html) |
| `menu_elegir`, `menu_volver` | [Electric switch (id 0026)](https://bigsoundbank.com/electric-switch-s0026.html) |

## Inquietud del fondo (2026-12-30)

`inquietud_fondo` (bucle de 32 s) e `inquietud_cerca_1–6` salen solo de grabaciones **CC0** que ya estaban en el juego, estiradas y con eco: `lata_1–4` y `ascensor_puertas`, `ascensor_sube` (orígenes arriba). Se crean con `Tools/audio/make_unease_sounds.py`. Van con el volumen de Ambiente.

## La nana del Huésped (2026-12-29)

Todo sintético y propio, con `Tools/audio/make_guest_hum.py`: melodía inventada, voz calculada, sin grabaciones ni voces de nadie (C-03).
- `huesped_nana` (bucle de 19,8 s): cuando ronda o se va. Es la pista de que no sabe que estás ahí.
- `huesped_murmullo` (bucle de 13 s): la misma, más grave y a trozos, mientras registra.

## Escopeta (2026-12-31)

Se montan con `Tools/audio/make_shotgun_sounds.py`; los originales están en `Downloads/Sonidos/Escopeta`.

| Archivo | Origen | Licencia |
|---|---|---|
| `escopeta_disparo` | Benelli Nova, calibre 12 (`Nova/O_21P.wav` y `O_17P.wav`), de [The Free Firearm Sound Library](https://opengameart.org/content/the-free-firearm-sound-library), elegido por el usuario entre cuatro. Más grave y con eco añadido | CC0 |
| `escopeta_abre`, `escopeta_carga`, `escopeta_cierra`, `escopeta_vacia`, `escopeta_vaina` | [Shotgun Reload Sound effects](https://opengameart.org/content/shotgun-reload-sound-effects) | CC0 |
| `escopeta_pitido` | Calculado, sin grabaciones | Propio |

El primer disparo que se usó llevaba trozos del sonido original de DOOM y se quitó el 2026-12-31. No volver a ponerlo.

## La camioneta no arranca (2026-12-31)

Solo grabaciones, **ninguna hecha por código** (pedido del usuario). Descargadas con su permiso; licencia **CC0** leída en cada ficha ese día. Originales en `Downloads\Sonidos\PiezasCamioneta`.
Se cortan, nivelan y empalman con `Tools/audio/make_repair_sounds.py`.

| Archivo del juego | Original |
|---|---|
| `montar_trinquete` (bucle) | [Small ratchet wrench (id 0794)](https://bigsoundbank.com/small-ratchet-s0794.html), Joseph Sardin |
| `montar_gasolina` (bucle) | [pour 1](https://freesound.org/people/piotrkier/sounds/700152/) y [pour 2](https://freesound.org/people/piotrkier/sounds/700153/), piotrkier; el MP3 de escucha de Freesound |
| `capo_cerrar` | [Car hood closing (id 0119)](https://bigsoundbank.com/car-hood-closing-s0119.html), Joseph Sardin |
| `cargador_pinzas` | [Electric shock (id 0134)](https://bigsoundbank.com/electric-shock-s0134.html), Joseph Sardin |
| `cargador_zumbido` (bucle) | [Electrical transformer hum #1 (id 0064)](https://bigsoundbank.com/electric-transformer-1-s0064.html), Joseph Sardin |
| `cargador_listo` | [Electric circuit breaker (id 1092)](https://bigsoundbank.com/electric-circuit-breaker-s1092.html), Joseph Sardin |
| `pieza_coger` | `lata_2`, que ya estaba en el juego (origen arriba) |

## Presión en Criogenia, Pedir auxilio y El traslado (2027-01-01)

Solo grabaciones, **ninguna hecha por código** (pedido del usuario). Descargadas con su permiso; licencia **CC0** leída en cada ficha. Originales en `Downloads\Sonidos\MisionesSorpresa`; de Freesound se usa el MP3 de escucha.
Se cortan, nivelan y empalman con `Tools/audio/make_surprise_sounds.py`.

| Archivo del juego | Original |
|---|---|
| `valvula_giro` | [Foley Mechanism Wheel Moderate Rusty Loop](https://freesound.org/people/Nox_Sound/sounds/559470/), Nox_Sound |
| `vapor_revienta` | [Pressure cooker (id 0805)](https://bigsoundbank.com/pressure-cooker-s0805.html), Joseph Sardin |
| `radio_ruido` (bucle) | [Short Wave Radio Noise 2](https://freesound.org/people/zmobie/sounds/257879/), zmobie |
| `radio_telegrafo` (bucle) | [SOS-MorseCode](https://freesound.org/people/Mediaman57/sounds/347147/), Mediaman57 |
| `chispas` (bucle) | [Short MIG/MAG welds (id 0952)](https://bigsoundbank.com/short-welds-s0952.html), Joseph Sardin |
| `capsula_latido` | [Heartbeat #4 (id 1929)](https://bigsoundbank.com/heart-beat-4-s1929.html), Joseph Sardin |
| `interruptor_salta`, `interruptor_sube` | [Electric circuit breaker (id 1092)](https://bigsoundbank.com/electric-circuit-breaker-s1092.html), Joseph Sardin |
