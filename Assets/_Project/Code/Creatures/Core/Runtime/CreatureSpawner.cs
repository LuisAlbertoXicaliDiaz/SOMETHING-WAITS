using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Elige las criaturas de la partida y las hace aparecer, solo en el host: al activarse una consola y tras un margen,
    /// en el punto más alejado de los jugadores. Una o dos (D-06), las que eligió el anfitrión o al azar (<see cref="MatchSetup"/>);
    /// no cambian hasta que la partida acaba. Los clientes las reciben como objetos de red, así que todos tienen las mismas.
    /// </summary>
    public sealed class CreatureSpawner : MonoBehaviour
    {
        [SerializeField] private CreatureRoster roster;
        [SerializeField] private NetworkConsole trigger;
        [SerializeField, Min(0f)] private float delaySeconds = 20f;
        [Tooltip("Margen, segunda criatura y velocidad de cada dificultad. Sin asignar, valores por defecto.")]
        [SerializeField] private MatchDifficultySettings difficulty;
        [Tooltip("Reglas de memoria entre partidas para evitar repetir parejas (solo host, D-07).")]
        [SerializeField] private CreatureHistorySettings historySettings;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Transform[] territory;
        [Tooltip("Delante de cada rejilla por la que cabe la criatura.")]
        [SerializeField] private Transform[] ducts = System.Array.Empty<Transform>();

        /// <summary>En cada equipo, al cargar la partida: los sonidos de las criaturas, antes de que aparezca ninguna.</summary>
        private void Awake() => StartCoroutine(CreatureSoundWarmup.Run());

        /// <summary>Las pruebas de otros sistemas la desactivan para no depender de la criatura.</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>Solo pruebas: sustituye el margen antes de aparecer (null = valor de la escena).</summary>
        public static float? DelayOverride { get; set; }

        /// <summary>Pruebas y depuración: criatura concreta en vez de al azar (null = al azar).</summary>
        public static string ForcedId { get; set; }

        /// <summary>Solo host: guarda la memoria de sorteos aleatorios en disco. Las pruebas lo desactivan.</summary>
        public static bool PersistHistory { get; set; } = true;

        /// <summary>
        /// El editor no recarga los scripts al darle a Play: sin esto, lo que dejan las pruebas
        /// (criatura desactivada) seguiría vigente al jugar después.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOverrides()
        {
            Enabled = true;
            DelayOverride = null;
            ForcedId = null;
            PersistHistory = true;
        }

        public Transform[] SpawnPoints => spawnPoints;
        public Transform[] Territory => territory;
        public Transform[] Ducts => ducts;
        /// <summary>La primera que apareció.</summary>
        public CreatureAgent Current { get; private set; }
        public IReadOnlyList<CreatureAgent> Spawned => spawned;
        public CreatureRoster Roster => roster;
        /// <summary>Solo host: la primera que ha tocado. Vacío hasta que empieza la partida. No mostrarlo (D-07).</summary>
        public string ChosenId => chosen.Count > 0 ? chosen[0] : string.Empty;
        /// <summary>Solo host: todas las de esta partida (una o dos).</summary>
        public IReadOnlyList<string> ChosenIds => chosen;

        private readonly List<string> chosen = new();
        private readonly List<CreatureAgent> spawned = new();

        private MatchDifficultySettings.Level Level =>
            difficulty != null ? difficulty.For(MatchSetup.Difficulty) : MatchDifficultySettings.Default(MatchSetup.Difficulty);

        private void OnEnable() => trigger.ServerActivated += OnTriggered;
        private void OnDisable() => trigger.ServerActivated -= OnTriggered;

        private void OnTriggered()
        {
            if (!Enabled || ChosenId.Length > 0) return;
            var nm = NetworkManager.Singleton;
            ServerChooseAll(Random.Range(1, int.MaxValue), nm != null ? nm.ConnectedClientsIds.Count : 1);
            StartCoroutine(SpawnLater());
        }

        private IEnumerator SpawnLater()
        {
            // El margen empieza a contar cuando los jugadores ya pueden moverse.
            yield return null;
            while (IntroSequence.IsPlaying) yield return null;
            var level = Level;
            yield return new WaitForSeconds(DelayOverride ?? level.FirstDelay);
            for (int i = 0; i < chosen.Count; i++)
            {
                if (i > 0) yield return new WaitForSeconds(DelayOverride ?? level.SecondDelay);
                var nm = NetworkManager.Singleton;
                if (nm == null || !nm.IsServer || spawnPoints == null || spawnPoints.Length == 0) yield break;
                // Espera un frame por si DoorNavBlocker acaba de actualizar puertas al autorizar la entrada.
                yield return null;
                Vector3 anchor = ResolveOpenAnchor();
                var candidates = spawnPoints.Where(p => p != null).Select(p => p.position).ToArray();
                // Lejos de los jugadores y, la segunda, también de la primera.
                var avoid = PreyRegistry.All.Select(b => b.Feet).Concat(spawned.Where(c => c != null).Select(c => c.transform.position)).ToArray();
                if (!TryChooseReachableSpawnPosition(candidates, anchor, avoid, out Vector3 at))
                {
                    // Mejor sin criatura que con una encerrada tras una puerta que no puede abrir.
                    Debug.LogError($"[CreatureSpawner] Ningún punto de aparición está conectado a la zona abierta {anchor}: la criatura no aparece. Revisa los puntos, la ronda y el NavMesh.", this);
                    yield break;
                }
                ServerSpawn(at, Random.Range(1, int.MaxValue), chosen[i]);
            }
        }

        /// <summary>
        /// Devuelve un punto de referencia dentro de la red principal abierta del mapa (pasillo/territorio),
        /// evitando usar la esclusa exterior que permanece cerrada antes de autorizar la entrada.
        /// Nunca es un punto de aparición: estaría conectado consigo mismo aunque la sala esté cerrada.
        /// </summary>
        public Vector3 ResolveOpenAnchor()
        {
            if (territory != null && territory.Length > 0)
            {
                for (int i = 0; i < territory.Length; i++)
                    if (territory[i] != null) return territory[i].position;
            }
            return trigger.transform.position;
        }

        /// <summary>
        /// Elige el punto de aparición conectado por NavMesh al área abierta inicial (<paramref name="openAnchor"/>),
        /// descartando salas aisladas tras puertas cerradas con tarjeta, herramienta o sin energía.
        /// No consulta información oculta de jugadores: la conectividad depende solo del mapa y las puertas.
        /// </summary>
        /// <returns>Falso si ningún punto tiene ruta completa o la referencia no está en el NavMesh: entonces no hay sitio seguro.</returns>
        public static bool TryChooseReachableSpawnPosition(
            IReadOnlyList<Vector3> candidates,
            Vector3 openAnchor,
            IReadOnlyList<Vector3> avoidPositions,
            out Vector3 chosen)
        {
            chosen = default;
            if (candidates == null || !NavMesh.SamplePosition(openAnchor, out var anchorHit, 4f, NavMesh.AllAreas)) return false;

            var path = new NavMeshPath();
            bool found = false;
            float bestDist = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (!NavMesh.SamplePosition(candidates[i], out var hit, 4f, NavMesh.AllAreas)) continue;
                if (!NavMesh.CalculatePath(hit.position, anchorHit.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;

                float minDist = float.MaxValue;
                for (int j = 0; avoidPositions != null && j < avoidPositions.Count; j++)
                    minDist = Mathf.Min(minDist, Vector3.Distance(avoidPositions[j], hit.position));
                if (found && minDist <= bestDist) continue;
                found = true;
                bestDist = minDist;
                chosen = hit.position;
            }
            return found;
        }

        /// <summary>Solo host: fija la primera criatura de esta partida (con un jugador). Las llamadas siguientes no la cambian.</summary>
        public string ServerChoose(int seed) => ServerChooseAll(seed, 1).FirstOrDefault() ?? string.Empty;

        /// <summary>
        /// Solo host: fija las criaturas de esta partida. Las elegidas en el menú (recortadas por D-06 según los jugadores)
        /// o, si no hay, al azar según los pesos, la memoria del anfitrión, sin repetir y sin juntar Residente y Trepador (D-14).
        /// </summary>
        public IReadOnlyList<string> ServerChooseAll(int seed, int players)
        {
            if (chosen.Count > 0) return chosen;
            if (ForcedId != null && roster.Find(ForcedId) != null)
            {
                chosen.Add(roster.Find(ForcedId).Value.Id);
                return chosen;
            }
            foreach (var id in MatchSetup.Resolve(players, MatchMaps.Current))
                if (roster.Find(id) is { } e) chosen.Add(e.Id);
            if (chosen.Count > 0) return chosen;

            int count = MatchSetup.RandomCount(MatchSetup.Difficulty, players);
            var rules = CreatureHistorySettings.Or(historySettings).ToRules();
            var history = PersistHistory ? CreatureHistoryStore.Load(maxEntries: rules.MaxHistoryEntries) : null;
            var picked = roster.PickWithHistory(count, seed, history, rules, id => MatchSetup.LivesIn(id, MatchMaps.Current));
            for (int i = 0; i < picked.Length; i++)
                if (roster.Find(picked[i]) is { } e) chosen.Add(e.Id);

            if (PersistHistory && history != null && chosen.Count > 0 && MatchSetup.IsRandom && !MatchSetup.IsNightmare)
            {
                history.Record(chosen, rules.MaxHistoryEntries);
                CreatureHistoryStore.Save(history);
            }
            return chosen;
        }

        /// <summary>Solo host. Público para pruebas. Sin <paramref name="id"/>, la primera de la partida.</summary>
        /// <summary>Bocas de los conductos agachados, ya sobre la navegación; las que no caen en suelo se descartan.</summary>
        private static (Vector3, Vector3)[] CrawlMouths()
        {
            var mouths = new List<(Vector3, Vector3)>();
            foreach (var (a, b) in MetalCrawlway.Mouths())
                if (NavMesh.SamplePosition(a, out var ha, 1f, NavMesh.AllAreas) && NavMesh.SamplePosition(b, out var hb, 1f, NavMesh.AllAreas))
                    mouths.Add((ha.position, hb.position));
            return mouths.ToArray();
        }

        public CreatureAgent ServerSpawn(Vector3 position, int seed, string id = null)
        {
            if (NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas)) position = hit.position;
            var entry = roster.Find(id ?? ServerChoose(seed));
            if (entry == null) return null;
            var instance = Instantiate(entry.Value.Prefab, position, Quaternion.Euler(0f, seed % 360, 0f));
            var agent = instance.GetComponent<CreatureAgent>();
            agent.ServerSetCreatureId(entry.Value.Id);
            EscapeCreatureTracker.ReportSpawned(entry.Value.Id);
            agent.ServerSetup(new CreatureHabitat(territory.Select(t => t.position).ToArray(), HidingSpot.All.Select(h => h.ExitPosition).ToArray(), ducts.Select(d => d.position).ToArray(), CrawlMouths()), seed, Level.CreatureSpeed, MatchSetup.IsNightmare, Level);
            instance.Spawn(destroyWithScene: true);
            spawned.Add(agent);
            if (Current == null) Current = agent;
            return agent;
        }
    }
}
