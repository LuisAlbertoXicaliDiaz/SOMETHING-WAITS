using System.Collections;
using System.Linq;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Elige la criatura de la partida y la hace aparecer, solo en el host: al activarse una consola y tras un margen,
    /// en el punto más alejado de los jugadores. Es una sola y no cambia hasta que la partida acaba; los clientes
    /// la reciben como objeto de red, así que todos tienen la misma.
    /// </summary>
    public sealed class CreatureSpawner : MonoBehaviour
    {
        [SerializeField] private CreatureRoster roster;
        [SerializeField] private NetworkConsole trigger;
        [SerializeField, Min(0f)] private float delaySeconds = 20f;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Transform[] territory;
        [Tooltip("Delante de cada rejilla por la que cabe la criatura.")]
        [SerializeField] private Transform[] ducts = System.Array.Empty<Transform>();

        /// <summary>Las pruebas de otros sistemas la desactivan para no depender de la criatura.</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>Solo pruebas: sustituye el margen antes de aparecer (null = valor de la escena).</summary>
        public static float? DelayOverride { get; set; }

        /// <summary>Pruebas y depuración: criatura concreta en vez de al azar (null = al azar).</summary>
        public static string ForcedId { get; set; }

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
        }

        public Transform[] SpawnPoints => spawnPoints;
        public Transform[] Territory => territory;
        public Transform[] Ducts => ducts;
        public CreatureAgent Current { get; private set; }
        public CreatureRoster Roster => roster;
        /// <summary>Solo host: la que ha tocado. Vacío hasta que empieza la partida. No mostrarlo (D-07).</summary>
        public string ChosenId { get; private set; } = string.Empty;

        private void OnEnable() => trigger.ServerActivated += OnTriggered;
        private void OnDisable() => trigger.ServerActivated -= OnTriggered;

        private void OnTriggered()
        {
            if (!Enabled || ChosenId.Length > 0) return;
            ServerChoose(Random.Range(1, int.MaxValue));
            StartCoroutine(SpawnLater());
        }

        private IEnumerator SpawnLater()
        {
            yield return new WaitForSeconds(DelayOverride ?? delaySeconds);
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer || Current != null) yield break;
            var farthest = spawnPoints.OrderByDescending(p => PreyRegistry.All.Count == 0 ? 0f : PreyRegistry.All.Min(b => Vector3.Distance(b.Feet, p.position))).First();
            ServerSpawn(farthest.position, Random.Range(1, int.MaxValue));
        }

        /// <summary>Solo host: fija la criatura de esta partida. Las llamadas siguientes no la cambian.</summary>
        public string ServerChoose(int seed)
        {
            if (ChosenId.Length > 0) return ChosenId;
            var entry = (ForcedId != null ? roster.Find(ForcedId) : null) ?? roster.Pick(seed);
            ChosenId = entry?.Id ?? string.Empty;
            return ChosenId;
        }

        /// <summary>Solo host. Público para pruebas.</summary>
        public CreatureAgent ServerSpawn(Vector3 position, int seed)
        {
            if (NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas)) position = hit.position;
            var entry = roster.Find(ServerChoose(seed));
            if (entry == null) return null;
            var instance = Instantiate(entry.Value.Prefab, position, Quaternion.Euler(0f, seed % 360, 0f));
            Current = instance.GetComponent<CreatureAgent>();
            Current.ServerSetup(new CreatureHabitat(territory.Select(t => t.position).ToArray(), HidingSpot.All.Select(h => h.ExitPosition).ToArray(), ducts.Select(d => d.position).ToArray()), seed);
            instance.Spawn(destroyWithScene: true);
            return Current;
        }
    }
}
