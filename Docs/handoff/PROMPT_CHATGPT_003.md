# PROMPT_CHATGPT_003 — Encargo de la Fase 1 (copia literal)

> Texto del handoff 003 tal como lo entregó el usuario (ChatGPT, dirección del proyecto). Se guarda en el repositorio como fuente de los requisitos y valores provisionales de la Fase 1. No editar: las desviaciones y su corrección se registran en [`../PHASE1_PROTOTYPE.md`](../PHASE1_PROTOTYPE.md).

---



<pasted_content id="b66a">
# HANDOFF 003 — INICIO DE FASE 1
## SOMETHING WAITS — Prototipo cooperativo en red

**Destinatario:** Claude Code  
**Rol:** Desarrollador principal e integrador.  
**Dirección del proyecto:** Usuario + ChatGPT.  
**Repositorio:** https://github.com/LuisAlbertoXicaliDiaz/SOMETHING-WAITS  
**Motor:** Unity 6000.6.2f1  
**Renderizado:** URP  
**Lenguaje:** C#  
**Networking:** Netcode for GameObjects con host autoritativo.  
**Estado:** AUTORIZADO PARA INICIAR LA FASE 1.

---

# 1. OBJETIVO GENERAL

Comienza el desarrollo de la **Fase 1: Prototipo en red** de SOMETHING WAITS.

La finalidad es convertir la estructura técnica creada durante la Fase 0 en un primer prototipo jugable de terror cooperativo.

Al finalizar esta fase, dos o más jugadores deberán poder:

- Entrar en una partida.
- Moverse en primera persona.
- Verse y sincronizar sus movimientos.
- Interactuar con puertas e interruptores.
- Recoger y soltar objetos.
- Administrar una linterna con batería.
- Generar estímulos físicos de ruido.
- Explorar un laboratorio greybox.
- Cooperar para completar un objetivo.
- Activar la extracción y terminar la prueba.

**IMPORTANTE:** Esta fase debe construir primero los sistemas fundamentales del juego. No implementes todavía las cuatro criaturas ni sistemas complejos de inteligencia artificial.

# 2. REGLAS OBLIGATORIAS DEL PROYECTO

Antes de modificar archivos:

1. Lee `AGENTS.md` y `CLAUDE.md`.
2. Lee `Docs/DECISIONS.md`.
3. Lee `Docs/GDD.md`.
4. Lee `Docs/SCOPE.md`.
5. Lee `Docs/TECHNICAL_DESIGN.md`.
6. Lee `Docs/TEST_PLAN.md`.
7. Revisa los módulos y dependencias creados durante la Fase 0.
8. Comprueba el estado de Git, la rama actual y los cambios pendientes.

La documentación oficial y las decisiones registradas son la fuente de verdad.

No elimines, reemplaces ni contradigas decisiones aprobadas.

## 2.1 Arquitectura

Respeta los 13 módulos existentes:

- Core
- Net
- World
- Players
- Inventory
- Missions
- Roles
- Creatures.Core
- Director
- MatchSetup
- Audio
- UI
- DebugTools

No crees módulos redundantes ni introduzcas dependencias circulares.

Mantén estas reglas:

- Core no depende de otros módulos.
- Nadie depende de UI ni DebugTools.
- El núcleo de criaturas no referencia criaturas concretas.
- Jugadores, mundo, inventario, misiones, roles y red no dependen de criaturas ni del Director.
- Los estímulos llegan a las criaturas desde el mundo, nunca mediante acceso directo a información privada de los jugadores.
- El cliente solicita las acciones y el host las valida.
- El servidor mantiene la autoridad sobre los estados importantes de la partida.

No concentres todos los sistemas en un único script.

Utiliza componentes pequeños, responsabilidades claras, interfaces cuando tengan sentido y configuración mediante datos cuando sea conveniente.

## 2.2 Decisiones de diseño que no debes modificar

- Juego cooperativo de 1 a 6 jugadores.
- Chat de voz por proximidad para todos los jugadores.
- Las criaturas NO pueden escuchar el chat de voz (C-06).
- Ninguna criatura puede imitar voces humanas.
- Los sonidos físicos sí pueden producir estímulos.
- Los pings de interfaz no son perceptibles por criaturas.
- Las frases rápidas no reproducen voces humanas.
- Los espectadores no pueden comunicarse con jugadores vivos.
- Reconexión de 60 segundos si el host sigue activo.
- No existe migración de host en v1.0.
- No se permite incorporación tardía.
- El Imitador está eliminado definitivamente.
- No implementar criaturas durante esta fase.
- No implementar memoria entre partidas.

El proveedor técnico de voz sigue pendiente. No selecciones Vivox, Steam Voice ni Dissonance por iniciativa propia. Mantén la arquitectura preparada para una futura integración sin inventar una implementación de voz.

# 3. ALCANCE DE LA FASE 1

Desarrolla los siguientes sistemas en este orden.

## FASE 1.1 — Controlador en primera persona y red

Objetivo: conseguir que dos jugadores puedan entrar y moverse simultáneamente.

Implementar:

- Controlador FPS.
- Cámara en primera persona.
- Movimiento sincronizado.
- Caminar.
- Correr.
- Agacharse.
- Resistencia.
- Conexión de host y cliente.
- Sincronización de posición y orientación.
- Identificación de jugadores.
- Aparición y desaparición de jugadores.
- Separación correcta de cámara y controles locales/remotos.

Valores iniciales provisionales:

| Parámetro | Valor |
|---|---:|
| Caminar | 3.2 m/s |
| Correr | 5.2 m/s |
| Agacharse | 1.8 m/s |
| Resistencia corriendo | 7 segundos |
| Recuperación completa | 8 segundos |

La cámara debe ofrecer una experiencia cómoda, sin movimientos exagerados.

Los valores deben ser configurables para poder ajustarlos durante las pruebas.

**Criterio de finalización:** dos jugadores pueden conectarse, moverse, verse y observar correctamente la sincronización.

## FASE 1.2 — Sistema de interacción

Implementar un sistema de interacción reutilizable.

Acciones iniciales:

- Abrir puertas.
- Cerrar puertas.
- Activar interruptores.
- Desactivar interruptores.
- Recoger objetos.
- Soltar objetos.
- Interactuar con generadores.
- Activar objetivos.

Requisitos:

- Interfaz visual para indicar objetos interactuables.
- Distancia máxima de interacción configurable.
- Validación por parte del host.
- Sincronización del resultado con todos los jugadores.
- Prevención de interacciones duplicadas o simultáneas inválidas.
- Feedback visual y sonoro básico.

No permitas que un cliente cambie directamente el estado de una puerta, objeto o generador.

## FASE 1.3 — Inventario básico

Implementar inventario de cuatro espacios.

Objetos de prueba:

1. Linterna.
2. Batería.
3. Llave.
4. Fusible.

Funciones:

- Recoger.
- Soltar.
- Consultar espacios disponibles.
- Seleccionar objeto.
- Utilizar objeto.
- Sincronizar inventario.
- Evitar duplicación de objetos.
- Validar operaciones en el host.

No implementar todavía peso, fabricación, economía ni mejoras.

## FASE 1.4 — Linterna y batería

Implementar una linterna funcional.

Valores iniciales provisionales:

- Duración: 6 minutos de uso continuo.
- Una batería de repuesto.
- Indicador de carga.
- Encendido y apagado.
- Consumo de energía.
- Agotamiento.
- Recarga mediante interacción.
- Tiempo de recarga inicial: 3 segundos.

Requisitos:

- El estado debe sincronizarse correctamente.
- La iluminación debe ser visible para los demás jugadores según el diseño de red.
- La batería no puede duplicarse ni recargarse gratuitamente.
- Los valores deben poder modificarse sin cambiar la lógica principal.

No implementar visión nocturna ni detección de criaturas.

## FASE 1.5 — Sistema de estímulos físicos

Implementar un sistema centralizado de estímulos de ruido.

Valores relativos provisionales:

| Acción | Intensidad |
|---|---:|
| Caminar | 10 |
| Agacharse | 3 |
| Correr | 25 |
| Abrir puerta lentamente | 8 |
| Abrir puerta rápidamente | 20 |
| Recoger objeto | 5 |
| Golpear estructura | 35 |
| Activar maquinaria | 45 |

Escala de 0 a 100.

Requisitos:

- Cada estímulo tiene posición de origen.
- Debe identificar el tipo de acción.
- Debe registrar intensidad.
- Debe registrar al jugador responsable cuando corresponda.
- Debe ser procesado por el host.
- Debe permitir futuras reglas de distancia y obstáculos.
- Debe contar con pruebas automáticas.
- Debe poder consultarse mediante herramientas de depuración.

**Importante:** no conectar todavía estos estímulos con criaturas. El sistema debe quedar preparado para futuras implementaciones.

El chat de voz, los pings y las frases rápidas no deben producir estímulos para las criaturas.

## FASE 1.6 — Laboratorio greybox

Construir un primer mapa funcional con geometría provisional.

Zonas:

A. Entrada y seguridad.
B. Pasillo central.
C. Laboratorio principal.
D. Almacén.
E. Sala del generador.
F. Zona de contención.
G. Extracción.

Distribución propuesta:

Entrada → Pasillo central → Laboratorio principal → Generador → Contención → Extracción.

El almacén debe ofrecer una ruta alternativa hacia el pasillo central.

Requisitos:

- Todas las zonas deben ser recorribles.
- Deben existir rutas alternativas.
- Debe haber puertas y accesos restringidos.
- Deben existir puntos de interacción.
- Debe haber iluminación de prueba.
- El mapa debe permitir probar la exploración cooperativa.
- Debe tener dimensiones suficientes para probar el movimiento y la sincronización.

El greybox será la base de distribución del Laboratorio definitivo, pero NO es el mapa comercial final.

No inviertas tiempo en arte definitivo, texturas complejas ni decoración innecesaria.

## FASE 1.7 — Objetivo cooperativo y extracción

Implementar una prueba sencilla:

1. Los jugadores aparecen en la entrada.
2. Deben encontrar un fusible en el laboratorio principal.
3. Deben llevarlo al generador.
4. Deben activar el generador.
5. Se habilita el acceso a contención.
6. Los jugadores activan el mecanismo de extracción.
7. Se reúnen en el ascensor.
8. La partida termina cuando se cumple la condición de extracción.

El estado de la misión debe ser autoritativo y sincronizado.

La misión debe poder completarse con dos jugadores y permitir pruebas con cantidades diferentes.

No implementar todavía recompensas, progresión, economía ni generación procedural.

# 4. SISTEMAS QUE DEBEN QUEDAR FUERA DE ESTA FASE

No implementar:

- Rastreador.
- Observador.
- Residente.
- Trepador.
- Sistema de aprendizaje de criaturas.
- Director de dificultad dinámica.
- Sistema de roles completo.
- Habilidades del Comunicador.
- Identificación de criaturas.
- Modo espectador completo.
- Chat de voz integrado.
- Chat de texto libre.
- Generación procedural de mapas.
- Arte final.
- Animaciones complejas.
- Sistema de progresión.
- Sistema de monetización.

La arquitectura debe permitir incorporarlos posteriormente sin reescribir el núcleo.

# 5. PRUEBAS Y CRITERIOS DE ACEPTACIÓN

La fase no se considera terminada simplemente porque el proyecto compile.

Debes verificar estos 12 criterios:

1. El proyecto abre en Unity 6000.6.2f1 sin errores.
2. El jugador puede caminar, correr y agacharse.
3. Dos jugadores pueden conectarse y verse.
4. El movimiento se sincroniza correctamente.
5. Las interacciones son validadas por el host.
6. Las puertas e interruptores se sincronizan.
7. La linterna consume batería y permite recargar.
8. Las acciones generan estímulos con las intensidades configuradas.
9. Los objetos se recogen, sueltan y sincronizan sin duplicarse.
10. El greybox permite recorrer todas las zonas.
11. Dos jugadores pueden completar el objetivo y activar la extracción.
12. Un cliente no puede modificar unilateralmente estados autoritativos.

## 5.1 Pruebas automatizadas

Implementa pruebas EditMode y PlayMode cuando corresponda.

Claude Code debe verificar:

- Compilación.
- Movimiento y cálculos de resistencia.
- Consumo y recarga de batería.
- Gestión del inventario.
- Validación de interacciones.
- Registro de estímulos.
- Transiciones de estados de misión.
- Reglas de autoridad del host.
- Dependencias entre módulos.

No afirmes que una prueba pasó si no la ejecutaste.

## 5.2 Pruebas manuales

Debes preparar instrucciones para que el responsable del proyecto pueda verificar:

- Apertura del Editor.
- Movimiento y cámara.
- Iluminación.
- Sensación de desplazamiento.
- Recorrido del laboratorio.
- Interacciones.
- Cooperación real entre jugadores.

Multiplayer Play Mode tiene limitaciones de cantidad de jugadores. Las pruebas de cinco y seis jugadores deberán realizarse con builds independientes cuando corresponda.

No marques una prueba manual como completada si no se ha ejecutado.

# 6. ORGANIZACIÓN DEL DESARROLLO

No desarrolles toda la fase en una sola modificación gigante.

Trabaja por hitos:

- Hito 1: controlador y red.
- Hito 2: interacción.
- Hito 3: inventario.
- Hito 4: linterna y batería.
- Hito 5: estímulos.
- Hito 6: greybox.
- Hito 7: misión y extracción.
- Hito 8: integración y QA.

Para cada hito:

1. Analiza los archivos que vas a modificar.
2. Presenta un plan breve.
3. Implementa únicamente ese alcance.
4. Ejecuta las pruebas correspondientes.
5. Corrige errores.
6. Documenta los cambios.
7. Informa qué queda pendiente.
8. Continúa con el siguiente hito si el anterior está verificado.

Evita modificar archivos de otros sistemas sin necesidad.

No sustituyas paquetes ni versiones fijadas durante la Fase 0 sin justificarlo.

## Git y control de versiones

- Crea una rama de trabajo específica para la Fase 1.
- No trabajes directamente sobre main.
- No hagas force-push.
- No elimines cambios previos del usuario.
- Realiza commits pequeños y descriptivos.
- No integres en main sin autorización.
- No subas secretos, credenciales ni archivos locales innecesarios.

# 7. DOCUMENTACIÓN

Actualiza la documentación a medida que implementes los sistemas.

Archivos relevantes:

- `Docs/DECISIONS.md`
- `Docs/GDD.md`
- `Docs/SCOPE.md`
- `Docs/TECHNICAL_DESIGN.md`
- `Docs/TEST_PLAN.md`
- Documentación específica de módulos, cuando corresponda.

Registra los valores provisionales como parámetros de prototipo, no como decisiones definitivas de v1.0.

No conviertas recomendaciones anteriores de ChatGPT en decisiones aprobadas.

No modifiques el estado de las decisiones oficiales sin autorización.

# 8. INFORMES Y COMUNICACIÓN CON CHATGPT

Al terminar cada hito, genera un informe breve que incluya:

1. Objetivo del hito.
2. Sistemas implementados.
3. Archivos creados.
4. Archivos modificados.
5. Arquitectura utilizada.
6. Pruebas ejecutadas.
7. Resultado real de las pruebas.
8. Problemas encontrados.
9. Decisiones técnicas que requieren aprobación.
10. Siguiente hito recomendado.

Al finalizar toda la Fase 1, genera:

`Docs/handoff/REPORT_CHATGPT_003.md`

El informe debe incluir:

- Resumen ejecutivo.
- Hitos completados.
- Sistemas implementados.
- Arquitectura final.
- Diagrama de dependencias actualizado.
- Pruebas automatizadas.
- Pruebas manuales pendientes.
- Evidencias de funcionamiento.
- Limitaciones conocidas.
- Deuda técnica.
- Cambios de documentación.
- Estado de cada criterio de aceptación.
- Recomendación sobre la preparación de la Fase 2.

No declares terminada la fase si quedan criterios de aceptación sin verificar.

# 9. INSTRUCCIÓN INICIAL

Comienza ahora.

Primero inspecciona el repositorio y confirma:

- Estado de Git.
- Rama actual.
- Integridad de la Fase 0.
- Estado de los tests.
- Estructura real de los módulos.
- Configuración de Unity.
- Posibles riesgos antes de comenzar.

Después presenta un plan de implementación de la Fase 1 dividido en los ocho hitos anteriores.

Si no existen bloqueos, comienza con el **Hito 1: controlador en primera persona y red**.

No esperes a que se implementen todos los sistemas para probar la arquitectura.

Trabaja de forma incremental, mantén la autoridad del host, respeta las decisiones del proyecto y prioriza un prototipo funcional y verificable sobre una implementación apresurada.

**La meta no es escribir mucho código: es conseguir que SOMETHING WAITS tenga su primera experiencia cooperativa funcional.**
</pasted_content id="b66a">
