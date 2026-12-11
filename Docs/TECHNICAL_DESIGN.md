# Diseño técnico — SOMETHING WAITS

> Versión 0.1 · 2026-12-10 · Decisiones: [`DECISIONS.md`](DECISIONS.md) · ADRs: [`decisions/`](decisions/)

## 1. Plataforma y versiones
- Unity **6000.6.2f1** (ADR-0001), URP, C#. Paquetes fijados en `Packages/manifest.json`.
- Multijugador: Netcode for GameObjects + Unity Transport; Steam en vertical slice (ADR-0003).

## 2. Principios
1. **Lógica en C# puro, presentación en componentes Unity.** Memoria, análisis, presión y composición de partida son clases sin dependencias de escena: deterministas con semilla y testeables en EditMode.
2. **Autoridad del host.** El cliente solicita; el host valida y aplica. Ninguna RPC de cliente aplica resultados directamente.
3. **Datos en ScriptableObjects** (roles, criaturas, mapas, curvas de dificultad).
4. **Sin "GameManager" monolítico** ni singletons globales para el "jugador local" (compatibilidad futura con pantalla dividida).
5. **Rendimiento desde el inicio:** percepción por ticks, estructuras sin asignaciones por frame.
6. **Frontera de percepción:** las criaturas solo reciben eventos de sus sensores; nunca consultan estado global de jugadores, interfaz, inventario u objetivos.

## 3. Estructura del proyecto

```
SOMETHING-WAITS/                  raíz Git = proyecto Unity
├─ Assets/
│  ├─ _Project/
│  │  ├─ Code/
│  │  │  ├─ Core/            SomethingWaits.Core           sin dependencias de juego
│  │  │  ├─ Networking/      SomethingWaits.Net            sesión, conexión, spawn, transporte
│  │  │  ├─ World/           SomethingWaits.World          zonas, puertas, energía, rastros, luz
│  │  │  ├─ Players/         SomethingWaits.Players
│  │  │  ├─ Inventory/       SomethingWaits.Inventory
│  │  │  ├─ Roles/           SomethingWaits.Roles
│  │  │  ├─ Missions/        SomethingWaits.Missions
│  │  │  ├─ MatchSetup/      SomethingWaits.MatchSetup     Run Composer
│  │  │  ├─ Director/        SomethingWaits.Director
│  │  │  ├─ Creatures/
│  │  │  │  ├─ Core/         SomethingWaits.Creatures.Core
│  │  │  │  └─ <Criatura>/   SomethingWaits.Creatures.<Criatura>  (se crean al implementarlas)
│  │  │  ├─ Audio/  UI/  DebugTools/
│  │  │  └─ Tests/           EditMode/ PlayMode/
│  │  ├─ Data/  Prefabs/  Scenes/  Settings/
│  ├─ Content/  Creatures/<Nombre>/  Maps/<Nombre>/
│  └─ ThirdParty/
├─ Packages/  ProjectSettings/
├─ Docs/
└─ Tools/                         scripts de compilación y tests en batch
```

### Dirección de dependencias
`Core ← Net ← World ← {Players, Inventory, Missions} ← Roles ← UI`; `World ← Creatures.Core ← {Creatures.<X>, Director} ← MatchSetup`
- `SomethingWaits.Creatures.Core` **nunca** referencia `SomethingWaits.Creatures.<X>`; las criaturas concretas no se referencian entre sí.
- Mundo, jugadores, inventario, misiones, roles y red **no** dependen de criaturas ni del director: la información llega a las criaturas solo como estímulos del mundo.
- Nada referencia `SomethingWaits.UI` ni `SomethingWaits.DebugTools`.
- Se verifica con `Tests/EditMode/ArchitectureTests.cs`. Assemblies y namespaces: `SomethingWaits.<Módulo>`.

## 4. Red
- Host autoritativo. Fin de partida si cae el host (ADR-0004). Sin incorporación tardía de jugadores nuevos, pero **reconexión en 60 s** para quien ya estaba en la partida (ADR-0005; detalles técnicos pendientes).
- Movimiento del jugador (propuesta T-22): autoridad del propietario con validación de velocidad en el host (`ServerMovementGuard`). Detalle en [`PHASE1_PROTOTYPE.md`](PHASE1_PROTOTYPE.md).
- Replicación: estado crítico con `NetworkVariable`/RPC validadas; criaturas replican solo presentación; Red de Escalada replica tramo + progreso.
- Pruebas: Multiplayer Play Mode (≤4 jugadores), builds independientes para 5–6, simulación de latencia y pérdida (Multiplayer Tools).

## 5. Criaturas
Ver [`design/CREATURES.md`](design/CREATURES.md), ADR-0007, ADR-0008, ADR-0009.
- El registro de eventos permite **reproducir** una partida: semilla + estímulos ordenados + decisiones aleatorias.
- Herramientas de depuración: sensores, grafo de zonas, memoria y confianza, estrategia activa y motivo.

## 6. Voz por proximidad
Aprobada en diseño; proveedor pendiente (ADR-0006). Módulo aislado; la lógica de criaturas no depende de él.
- El audio de voz **nunca** se conecta a la percepción de las criaturas (C-06).
- Los espectadores no emiten voz hacia los vivos (D-16).
- Las frases rápidas (C-07) son un sistema aparte, sin voces humanas; diseño técnico pendiente.

## 7. Compilación y pruebas
- `Tools/run-editmode-tests.ps1`: compila y ejecuta los tests EditMode en batch (el Editor debe estar cerrado). Resultados en `TestResults/`, log en `BuildLogs/`.
- Una compilación correcta **no** valida comportamiento: ver [`TEST_PLAN.md`](TEST_PLAN.md).
