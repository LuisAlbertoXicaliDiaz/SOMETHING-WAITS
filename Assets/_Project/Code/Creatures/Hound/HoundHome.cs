using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>
    /// La casa de Dogdi: sus rincones, los límites del Bioterio y la celda que guarda. El host lo hace aparecer al empezar la partida.
    /// No pasa por el sorteo ni cuenta para el máximo de D-06. Solo existe en el laboratorio.
    /// </summary>
    public sealed class HoundHome : MonoBehaviour, IHoundHome
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private NetworkConsole trigger;
        [SerializeField] private Transform[] dens = System.Array.Empty<Transform>();
        [Tooltip("La lámpara de cada rincón, en el mismo orden. Vacía: siempre a oscuras.")]
        [SerializeField] private PoweredLights[] lamps = System.Array.Empty<PoweredLights>();
        [SerializeField] private Bounds territory, cell;
        [SerializeField] private Transform cellDoor, guardPost;
        [Tooltip("El candado de la celda.")]
        [SerializeField] private MonoBehaviour padlock;

        private Vector3[] points;

        public static HoundHome Current { get; private set; }
        /// <summary>Las pruebas de otros sistemas lo apagan para no depender de él.</summary>
        public static bool Enabled { get; set; } = true;
        public static int Difficulty => (int)MatchSetup.Difficulty;

        /// <summary>El editor no recarga los scripts al darle a Play: lo que dejan las pruebas no debe llegar a una partida.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOverrides()
        {
            Enabled = true;
            Current = null;
        }

        /// <summary>Solo host.</summary>
        public CreatureAgent Agent { get; private set; }

        public IReadOnlyList<Vector3> Dens => points ??= dens.Select(d => d.position).ToArray();
        public bool IsDark(int den) => lamps[den] == null || !lamps[den].IsLit;
        public Bounds Territory => territory;
        public Bounds Cell => cell;
        public Vector3 CellDoor => cellDoor.position;
        public Vector3 GuardPost => guardPost.position;
        public bool CellLooted => padlock is IGuardedCell guarded && guarded.IsLooted;

        private void Awake() => Current = this;
        private void OnDestroy() { if (Current == this) Current = null; }
        private void OnEnable() => trigger.ServerActivated += OnTriggered;
        private void OnDisable() => trigger.ServerActivated -= OnTriggered;

        private void OnTriggered()
        {
            if (Enabled && Agent == null) StartCoroutine(SpawnSoon());
        }

        private IEnumerator SpawnSoon()
        {
            yield return null;
            while (IntroSequence.IsPlaying) yield return null;
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer && Agent == null) ServerSpawn(Random.Range(1, int.MaxValue));
        }

        /// <summary>Solo host. En uno de los tres rincones oscuros más cercanos a la celda, mirando hacia donde se le ve.</summary>
        public CreatureAgent ServerSpawn(int seed)
        {
            var near = Enumerable.Range(0, dens.Length).Where(IsDark).OrderBy(i => Vector3.Distance(Dens[i], CellDoor)).Take(3).ToArray();
            int den = near.Length > 0 ? near[new System.Random(seed).Next(near.Length)] : 0;
            var body = Instantiate(prefab, Dens[den], dens[den].rotation);
            Agent = body.GetComponent<CreatureAgent>();
            Agent.ServerSetCreatureId(MatchSetup.HoundId);
            Agent.ServerSetup(new CreatureHabitat(Dens), seed);
            body.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
            return Agent;
        }
    }
}
