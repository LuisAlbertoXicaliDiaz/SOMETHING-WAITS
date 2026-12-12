using System.Collections;
using System.Linq;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Hace aparecer la criatura de la partida, solo en el host: al activarse una consola y tras un margen,
    /// en el punto más alejado de los jugadores. Una sola criatura en el prototipo.
    /// </summary>
    public sealed class CreatureSpawner : MonoBehaviour
    {
        [SerializeField] private NetworkObject prefab;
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

        /// <summary>
        /// El editor no recarga los scripts al darle a Play: sin esto, lo que dejan las pruebas
        /// (criatura desactivada) seguiría vigente al jugar después.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOverrides()
        {
            Enabled = true;
            DelayOverride = null;
        }

        public Transform[] SpawnPoints => spawnPoints;
        public Transform[] Territory => territory;
        public Transform[] Ducts => ducts;
        public CreatureAgent Current { get; private set; }

        private void OnEnable() => trigger.ServerActivated += OnTriggered;
        private void OnDisable() => trigger.ServerActivated -= OnTriggered;

        private void OnTriggered()
        {
            if (Enabled) StartCoroutine(SpawnLater());
        }

        private IEnumerator SpawnLater()
        {
            yield return new WaitForSeconds(DelayOverride ?? delaySeconds);
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer || Current != null) yield break;
            var farthest = spawnPoints.OrderByDescending(p => PreyRegistry.All.Count == 0 ? 0f : PreyRegistry.All.Min(b => Vector3.Distance(b.Feet, p.position))).First();
            ServerSpawn(farthest.position, Random.Range(1, int.MaxValue));
        }

        /// <summary>Solo host. Público para pruebas.</summary>
        public CreatureAgent ServerSpawn(Vector3 position, int seed)
        {
            if (NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas)) position = hit.position;
            var instance = Instantiate(prefab, position, Quaternion.Euler(0f, seed % 360, 0f));
            Current = instance.GetComponent<CreatureAgent>();
            Current.ServerSetup(new CreatureHabitat(territory.Select(t => t.position).ToArray(), HidingSpot.All.Select(h => h.ExitPosition).ToArray(), ducts.Select(d => d.position).ToArray()), seed);
            instance.Spawn(destroyWithScene: true);
            return Current;
        }
    }
}
